// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using GameVoice;

namespace GameVoice.Desktop;

internal sealed class TesseractOcr : ITextRecognizer, IDisposable
{
    private const string ModelHash = "7d4322bd2a7749724879683fc3912cb542f19906c83bcc1a52132556427170b2";
    private const int ModelBytes = 4_113_088;
    private readonly object gate = new();
    private nint engine;

    public TesseractOcr()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "models", "eng.traineddata");
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length != ModelBytes) throw new InvalidDataException("The English OCR model has an unexpected length.");
        var model = new byte[ModelBytes];
        file.ReadExactly(model);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(model), Convert.FromHexString(ModelHash)))
            throw new InvalidDataException("The English OCR model does not match its pinned SHA256.");
        engine = Native.Create(model, model.Length);
        if (engine == 0) throw new InvalidOperationException("Tesseract could not initialize the pinned model.");
    }

    public async ValueTask<string> ReadAsync(PixelFrame frame, CancellationToken token)
    {
        frame.Validate();
        if (frame.Width < 2 || frame.Height < 2 || frame.Width * frame.Height > 2_100_000)
            throw new ArgumentException("OCR region is too small or exceeds 2.1 million pixels. Select a smaller text region.");
        return await Task.Run(() => Read(frame, token), token).ConfigureAwait(false);
    }

    private string Read(PixelFrame frame, CancellationToken token)
    {
        var gray = new byte[frame.Width * frame.Height];
        for (var pixel = 0; pixel < gray.Length; pixel++)
        {
            var at = pixel * 4;
            gray[pixel] = (byte)((29 * frame.Bgra[at] + 150 * frame.Bgra[at + 1] + 77 * frame.Bgra[at + 2]) >> 8);
        }

        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            ObjectDisposedException.ThrowIf(engine == 0, this);
            var bytes = new byte[8192];
            var count = Native.Read(engine, gray, frame.Width, frame.Height, bytes, bytes.Length);
            token.ThrowIfCancellationRequested();
            if (count < 0 || count >= bytes.Length) throw new InvalidOperationException("Local OCR failed.");
            return Encoding.UTF8.GetString(bytes, 0, count);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (engine == 0) return;
            Native.Close(engine);
            engine = 0;
        }
    }

    private static class Native
    {
        private const string Library = "GameVoice.Ocr.dll";
        private const DllImportSearchPath Search = DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32;
        [DllImport(Library, EntryPoint = "gv_create", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(Search)]
        internal static extern nint Create(byte[] model, int count);
        [DllImport(Library, EntryPoint = "gv_read", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(Search)]
        internal static extern int Read(nint engine, byte[] pixels, int width, int height, [Out] byte[] text, int capacity);
        [DllImport(Library, EntryPoint = "gv_close", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(Search)]
        internal static extern void Close(nint engine);
    }
}
