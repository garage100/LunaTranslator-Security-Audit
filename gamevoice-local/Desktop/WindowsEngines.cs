// SPDX-License-Identifier: GPL-3.0-only
using GameVoice;
using Windows.Media.Core;
using Windows.Media.Playback;
using OneCore = Windows.Media.SpeechSynthesis;
using Sapi = System.Speech.Synthesis;

namespace GameVoice.Desktop;

internal sealed record InstalledVoice(string Id, string Label, VoiceRole Role, bool OneCore)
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
            foreach (var voice in OneCore.SpeechSynthesizer.AllVoices.Where(voice => IsEnglish(voice.Language)))
            {
                var role = voice.Gender == OneCore.VoiceGender.Male ? VoiceRole.Male : VoiceRole.Female;
                voices.Add(new InstalledVoice("OneCore:" + voice.Id, $"{voice.DisplayName} · Windows",
                    role, true));
            }
        }
        catch (Exception error) when (IsEngineFailure(error)) { }
        try
        {
            using var sapi = new Sapi.SpeechSynthesizer();
            foreach (var voice in sapi.GetInstalledVoices().Where(voice => voice.Enabled && IsEnglish(voice.VoiceInfo.Culture.Name) && IsMicrosoft(voice.VoiceInfo)))
            {
                var info = voice.VoiceInfo;
                var role = info.Gender switch
                {
                    Sapi.VoiceGender.Male => VoiceRole.Male,
                    Sapi.VoiceGender.Female => VoiceRole.Female,
                    _ => VoiceRole.Narrator
                };
                voices.Add(new InstalledVoice("SAPI:" + info.Id, $"{info.Name} · SAPI", role, false));
            }
        }
        catch (Exception error) when (IsEngineFailure(error)) { }
        return voices;
    }

    private static bool IsMicrosoft(Sapi.VoiceInfo info) =>
        info.AdditionalInfo.TryGetValue("Vendor", out var vendor) &&
        string.Equals(vendor, "Microsoft", StringComparison.OrdinalIgnoreCase);

    private static bool IsEnglish(string value) =>
        string.Equals(value, "en", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("en-", StringComparison.OrdinalIgnoreCase);

    private static bool IsEngineFailure(Exception error) =>
        error is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException
            or ArgumentException or UnauthorizedAccessException;

    public async Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        var voices = Voices();
        var requested = voices.FirstOrDefault(voice => voice.Id == request.VoiceId);
        var primary = requested ?? voices.FirstOrDefault(voice => voice.OneCore) ?? voices.FirstOrDefault();
        if (primary is null) throw new InvalidOperationException("No installed English speech voice.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(180));
        if (primary.OneCore)
        {
            try
            {
                await SpeakOneCore(primary.Id, request, timeout.Token);
                return;
            }
            catch (Exception error) when (IsEngineFailure(error) && !timeout.IsCancellationRequested)
            {
                primary = voices.FirstOrDefault(voice => !voice.OneCore && voice.Role == primary.Role) ??
                    voices.FirstOrDefault(voice => !voice.OneCore) ?? throw new InvalidOperationException("Windows voice failed and no local SAPI fallback is installed.", error);
            }
        }
        await SpeakSapi(primary.Id, request, timeout.Token);
    }

    private static async Task SpeakOneCore(string id, SpeechRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var synth = new OneCore.SpeechSynthesizer();
        synth.Voice = OneCore.SpeechSynthesizer.AllVoices.First(voice => "OneCore:" + voice.Id == id);
        synth.Options.SpeakingRate = 1 + request.Rate * 0.09;
        using var stream = await synth.SynthesizeTextToStreamAsync(request.Text).AsTask(token);
        token.ThrowIfCancellationRequested();
        using var source = MediaSource.CreateFromStream(stream, stream.ContentType);
        using var player = new MediaPlayer { Volume = request.Volume / 100.0 };
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        player.MediaEnded += (_, _) => completion.TrySetResult();
        player.MediaFailed += (_, _) => completion.TrySetException(new InvalidOperationException("Local audio playback failed."));
        player.Source = source;
        player.Play();
        try { await completion.Task.WaitAsync(token); }
        finally { player.Pause(); player.Source = null; }
    }

    private static async Task SpeakSapi(string id, SpeechRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var synth = new Sapi.SpeechSynthesizer();
        var voice = synth.GetInstalledVoices().First(item => item.Enabled && IsMicrosoft(item.VoiceInfo) && "SAPI:" + item.VoiceInfo.Id == id);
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
        try { await completion.Task.WaitAsync(token); }
        finally { if (token.IsCancellationRequested) synth.SpeakAsyncCancelAll(); }
    }
}
