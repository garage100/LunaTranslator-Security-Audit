// SPDX-License-Identifier: GPL-3.0-only
using GameVoice;
using GameVoice.Neural;
using Sapi = System.Speech.Synthesis;

namespace GameVoice.Desktop;

internal sealed record InstalledVoice(string Id, string Label, VoiceRole Role)
{
    public override string ToString() => Label;
}

internal sealed class WindowsSpeech : ILocalSpeech
{
    public static IReadOnlyList<InstalledVoice> Voices()
    {
        var voices = new List<InstalledVoice>();
        try
        {
            using var sapi = new Sapi.SpeechSynthesizer();
            foreach (var voice in sapi.GetInstalledVoices().Where(voice => voice.Enabled && IsMicrosoftEnglish(voice.VoiceInfo)))
            {
                var info = voice.VoiceInfo;
                var role = info.Gender switch
                {
                    Sapi.VoiceGender.Male => VoiceRole.Male,
                    Sapi.VoiceGender.Female => VoiceRole.Female,
                    _ => VoiceRole.Narrator
                };
                voices.Add(new InstalledVoice("SAPI:" + info.Id, $"{info.Name} · {info.Culture.Name} · Windows SAPI", role));
            }
        }
        catch (Exception error) when (error is InvalidOperationException or NotSupportedException or
            System.Runtime.InteropServices.COMException or ArgumentException or UnauthorizedAccessException) { }
        return voices;
    }

    private static bool IsMicrosoftEnglish(Sapi.VoiceInfo info) =>
        info.Culture.TwoLetterISOLanguageName == "en" &&
        info.AdditionalInfo.TryGetValue("Vendor", out var vendor) &&
        string.Equals(vendor, "Microsoft", StringComparison.OrdinalIgnoreCase);

    public async Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var inventory = Voices();
        var selected = inventory.FirstOrDefault(voice => voice.Id == request.SapiVoiceId) ??
            inventory.FirstOrDefault(voice => voice.Role == request.Role) ?? inventory.FirstOrDefault();
        if (selected is null) throw new InvalidOperationException("No installed Microsoft English SAPI fallback.");
        using var synth = new Sapi.SpeechSynthesizer();
        var voice = synth.GetInstalledVoices().First(item => item.Enabled && IsMicrosoftEnglish(item.VoiceInfo)
            && "SAPI:" + item.VoiceInfo.Id == selected.Id);
        synth.SelectVoice(voice.VoiceInfo.Name);
        synth.SetOutputToDefaultAudioDevice();
        synth.Rate = request.Rate;
        synth.Volume = request.Volume;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        synth.SpeakCompleted += (_, eventArgs) =>
        {
            if (eventArgs.Error is not null) completion.TrySetException(eventArgs.Error);
            else if (eventArgs.Cancelled) completion.TrySetCanceled();
            else completion.TrySetResult();
        };
        synth.SpeakAsync(request.Text);
        try { await completion.Task.WaitAsync(TimeSpan.FromMinutes(3), token); }
        finally { if (!completion.Task.IsCompleted) synth.SpeakAsyncCancelAll(); }
    }
}

internal sealed class KokoroSpeech(Action<string> report) : ILocalSpeech, IDisposable
{
    private KokoroEngine? engine;
    private int threads;
    private bool unavailable;

    public Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        // SpeechQueue owns the single worker. A cancelled in-flight native call
        // returns before another request begins, and its audio is discarded.
        token.ThrowIfCancellationRequested();
        if (request.Volume == 0) return Task.CompletedTask;
        if (unavailable) throw new InvalidOperationException("Kokoro initialization previously failed.");
        var id = request.VoiceId ?? KokoroCatalog.DefaultVoice;
        if (engine is null || threads != request.CpuThreads)
        {
            engine?.Dispose();
            engine = null;
            try
            {
                report("Loading local Kokoro weights");
                var root = AppContext.BaseDirectory;
                var precision = File.Exists(Path.Combine(root, "kokoro", "model.onnx"))
                    ? KokoroPrecision.Float32 : KokoroPrecision.Int8;
                engine = new KokoroEngine(root, request.CpuThreads, precision);
                threads = request.CpuThreads;
                report("Kokoro weights verified and loaded");
            }
            catch { unavailable = true; throw; }
        }
        token.ThrowIfCancellationRequested();
        var pcm = engine.Synthesize(request.Text, id, 1 + request.Rate * 0.09f, token);
        token.ThrowIfCancellationRequested();
        WinMmPlayback.Play(KokoroEngine.ToWave(pcm, request.Volume), token);
        return Task.CompletedTask;
    }

    public void Dispose() => engine?.Dispose();
}
