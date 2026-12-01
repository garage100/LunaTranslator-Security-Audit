// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace GameVoice.Neural;

internal static class Native
{
    private const string Sherpa = "GameVoice.Sherpa";
    private static readonly object Gate = new();
    private static nint handle;
    private static string? boundAssets;

    static Native() => NativeLibrary.SetDllImportResolver(typeof(Native).Assembly,
        (name, _, _) => name == Sherpa ? handle : 0);

    public static void Bind(string assets)
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("Kokoro requires an x64 process.");
        lock (Gate)
        {
            if (handle != 0)
            {
                if (boundAssets != assets) throw new InvalidOperationException("Inconsistent native asset directory.");
                return;
            }
            var windows = OperatingSystem.IsWindows();
            var platform = windows ? "win-x64" : OperatingSystem.IsLinux() ? "linux-x64" :
                throw new PlatformNotSupportedException();
            Assets.VerifyNative(assets, platform);
            var parent = Path.Combine(assets, "native", platform);
            var dll = Path.Combine(parent, windows ? "sherpa-onnx-c-api.dll" : "libsherpa-onnx-c-api.so");
            var ort = Path.Combine(parent, windows ? "onnxruntime.dll" : "libonnxruntime.so");
            var search = DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.System32;
            var runtime = windows ? NativeLibrary.Load(ort, typeof(Native).Assembly, search) : NativeLibrary.Load(ort);
            DisableOrtTelemetry(runtime);
            handle = windows ? NativeLibrary.Load(dll, typeof(Native).Assembly, search) : NativeLibrary.Load(dll);

            var version = Marshal.GetDelegateForFunctionPointer<GetVersion>(
                NativeLibrary.GetExport(handle, "SherpaOnnxGetVersionStr"))();
            if (Marshal.PtrToStringUTF8(version) != "1.13.8") throw new InvalidOperationException("Unexpected Sherpa-ONNX version.");
            boundAssets = assets;
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint GetApiBase();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint GetVersion();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint GetApi(uint version);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint CreateEnv(int logLevel, [MarshalAs(UnmanagedType.LPUTF8Str)] string id, out nint env);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint DisableTelemetry(nint env);

    private static void DisableOrtTelemetry(nint library)
    {
        var root = Marshal.GetDelegateForFunctionPointer<GetApiBase>(NativeLibrary.GetExport(library, "OrtGetApiBase"))();
        if (root == 0) throw new InvalidOperationException("Invalid ONNX Runtime API base.");
        var version = Marshal.GetDelegateForFunctionPointer<GetVersion>(Marshal.ReadIntPtr(root, IntPtr.Size))();
        if (Marshal.PtrToStringUTF8(version) != "1.28.2") throw new InvalidOperationException("Unexpected ONNX Runtime version.");
        // OrtApi v1 exposes CreateEnv at slot 3 and DisableTelemetryEvents at slot 6.
        // Retain this environment reference for the process lifetime. Sherpa obtains
        // the same ORT environment when it opens its session in this loaded library.
        var api = Marshal.GetDelegateForFunctionPointer<GetApi>(Marshal.ReadIntPtr(root))(1);
        if (api == 0) throw new InvalidOperationException("ONNX Runtime ABI v1 is unavailable.");
        var create = Marshal.GetDelegateForFunctionPointer<CreateEnv>(Marshal.ReadIntPtr(api, 3 * IntPtr.Size));
        var disable = Marshal.GetDelegateForFunctionPointer<DisableTelemetry>(Marshal.ReadIntPtr(api, 6 * IntPtr.Size));
        if (create(3, "GameVoice", out var environment) != 0 || environment == 0 || disable(environment) != 0)
            throw new InvalidOperationException("ONNX Runtime telemetry could not be disabled.");
    }

    // ABI from sherpa-onnx/c-api/c-api.h at the pinned v1.13.8 revision.
    // Sizes describe unused sibling model structs on x64. All omitted fields are zero.
    [StructLayout(LayoutKind.Sequential, Size = 56)] internal struct VitsConfig { }
    [StructLayout(LayoutKind.Sequential, Size = 56)] internal struct MatchaConfig { }
    [StructLayout(LayoutKind.Sequential, Size = 40)] internal struct KittenConfig { }
    [StructLayout(LayoutKind.Sequential, Size = 64)] internal struct ZipvoiceConfig { }
    [StructLayout(LayoutKind.Sequential, Size = 64)] internal struct PocketConfig { }
    [StructLayout(LayoutKind.Sequential, Size = 56)] internal struct SupertonicConfig { }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KokoroConfig
    {
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Model;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Voices;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Tokens;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string DataDirectory;
        public float LengthScale;
        private nint dictionary, lexicon;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Language;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ModelConfig
    {
        private VitsConfig vits;
        public int Threads;
        private int debug;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Provider;
        private MatchaConfig matcha;
        public KokoroConfig Kokoro;
        private KittenConfig kitten;
        private ZipvoiceConfig zipvoice;
        private PocketConfig pocket;
        private SupertonicConfig supertonic;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct TtsConfig
    {
        public ModelConfig Model;
        private nint ruleFsts;
        public int MaxSentences;
        private nint ruleFars;
        public float SilenceScale;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct GenerationConfig
    {
        public float SilenceScale, Speed;
        public int Speaker;
        private nint referenceAudio;
        private int referenceAudioLength, referenceSampleRate;
        private nint referenceText;
        private int steps;
        [MarshalAs(UnmanagedType.LPUTF8Str)] public string Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Audio { public nint Samples; public int Count, Rate; }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    internal delegate int Progress(nint samples, int count, float fraction, nint arg);

    [DllImport(Sherpa, EntryPoint = "SherpaOnnxCreateOfflineTts", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint Create(ref TtsConfig config);
    [DllImport(Sherpa, EntryPoint = "SherpaOnnxDestroyOfflineTts", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void Destroy(nint engine);
    [DllImport(Sherpa, EntryPoint = "SherpaOnnxOfflineTtsSampleRate", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int SampleRate(nint engine);
    [DllImport(Sherpa, EntryPoint = "SherpaOnnxOfflineTtsNumSpeakers", CallingConvention = CallingConvention.Cdecl)]
    internal static extern int Speakers(nint engine);
    [DllImport(Sherpa, EntryPoint = "SherpaOnnxOfflineTtsGenerateWithConfig", CallingConvention = CallingConvention.Cdecl)]
    internal static extern nint Generate(nint engine, [MarshalAs(UnmanagedType.LPUTF8Str)] string text,
        ref GenerationConfig config, Progress progress, nint arg);
    [DllImport(Sherpa, EntryPoint = "SherpaOnnxDestroyOfflineTtsGeneratedAudio", CallingConvention = CallingConvention.Cdecl)]
    internal static extern void DestroyAudio(nint audio);
}
