// SPDX-License-Identifier: GPL-3.0-only
using System.Text.RegularExpressions;

namespace GameVoice;

public sealed record PixelFrame(int Width, int Height, byte[] Bgra)
{
    public void Validate()
    {
        if (Width is < 1 or > 4096 || Height is < 1 or > 4096 ||
            (long) Width * Height * 4 != Bgra.Length || Bgra.Length > 36_000_000)
            throw new ArgumentException("Invalid BGRA image.");
    }
}

public interface ITextRecognizer
{
    ValueTask<string> ReadAsync(PixelFrame frame, CancellationToken cancellationToken);
}

public interface IPortraitMatcher
{
    ValueTask<string?> FindCharacterAsync(PixelFrame portrait, CancellationToken cancellationToken);
}

public sealed record Dialogue(string Text, string Speaker, VoiceRole Role);

public sealed class RecognitionSession(ITextRecognizer recognizer)
{
    private const long ForcedScanMs = 1400;
    private readonly ChangeDetector dialogueDetector = new();
    private readonly ChangeDetector speakerDetector = new();
    private readonly TextStabilizer stabilizer = new();
    private string currentSpeaker = "";
    public int OcrCalls { get; private set; }
    public string LatestText { get; private set; } = "";
    public string LatestSpeaker => currentSpeaker;
    public int SceneEpoch => stabilizer.SceneEpoch;

    public async ValueTask<Dialogue?> ObserveAsync(PixelFrame frame, PixelFrame? speaker,
        Profile profile, long now, CancellationToken token)
    {
        if (speaker is null) currentSpeaker = "";
        else if (speakerDetector.ShouldRead(speaker, now, ForcedScanMs))
        {
            var result = Profile.Normalize(await recognizer.ReadAsync(speaker, token));
            currentSpeaker = result.Length <= 80 && !result.Any(char.IsControl) ? result : "";
            OcrCalls++;
        }
        if (dialogueDetector.ShouldRead(frame, now, ForcedScanMs) || stabilizer.NeedsConfirmation(now, profile.StabilizationMs))
        {
            LatestText = NormalizeDialogue(await recognizer.ReadAsync(frame, token));
            OcrCalls++;
            return stabilizer.Observe(LatestText, currentSpeaker, profile, now);
        }
        return null;
    }

    // Preserve the spoken line across a foreground change. It remains the same
    // observation unless a different line or a sustained blank is seen.
    public void Pause()
    {
        dialogueDetector.Clear();
        speakerDetector.Clear();
        stabilizer.Pause();
        LatestText = "";
        currentSpeaker = "";
    }

    private static string NormalizeDialogue(string? text)
    {
        var clean = Regex.Replace(text ?? "", @"[\s\p{C}]+", " ").Trim();
        return clean.Length is > 0 and <= 1600 && clean.Any(char.IsLetterOrDigit) ? clean : "";
    }
}

internal sealed class TextStabilizer
{
    private string candidate = "";
    private string candidateSpeaker = "";
    private string previouslySpoken = "";
    private string previouslySpokenSpeaker = "";
    private long candidateSince;
    private long blankSince = -1;
    private long lastReading = -1;
    private bool pending;
    public int SceneEpoch { get; private set; }

    public bool NeedsConfirmation(long now, int dwell) =>
        (pending && now - candidateSince >= dwell || blankSince >= 0 && now - blankSince >= dwell) &&
        now - lastReading >= 210;

    public Dialogue? Observe(string text, string speaker, Profile profile, long now)
    {
        lastReading = now;
        if (text.Length == 0)
        {
            candidate = "";
            pending = false;
            if (blankSince < 0) blankSince = now;
            if (now - blankSince >= profile.StabilizationMs)
            {
                if (previouslySpoken.Length > 0) SceneEpoch++;
                previouslySpoken = "";
                previouslySpokenSpeaker = "";
                blankSince = -1;
            }
            return null;
        }
        blankSince = -1;
        if (!string.Equals(text, candidate, StringComparison.Ordinal) ||
            !string.Equals(speaker, candidateSpeaker, StringComparison.OrdinalIgnoreCase))
        {
            candidate = text;
            candidateSpeaker = speaker;
            candidateSince = now;
            pending = true;
            return null;
        }
        if (!pending || now - candidateSince < profile.StabilizationMs) return null;
        pending = false;
        if (string.Equals(previouslySpoken, text, StringComparison.OrdinalIgnoreCase) &&
            (speaker.Length == 0 || previouslySpokenSpeaker.Length == 0 ||
             string.Equals(previouslySpokenSpeaker, speaker, StringComparison.OrdinalIgnoreCase))) return null;
        // A late typewriter continuation should not replay the prefix.
        if (previouslySpoken.Length >= 4 && text.StartsWith(previouslySpoken, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(previouslySpokenSpeaker, speaker, StringComparison.OrdinalIgnoreCase)) return null;
        previouslySpoken = text;
        previouslySpokenSpeaker = speaker;
        return new Dialogue(text, speaker, profile.RoleFor(speaker));
    }

    public void Pause()
    {
        candidate = "";
        pending = false;
        blankSince = -1;
    }
}

internal sealed class ChangeDetector
{
    private const int Columns = 32;
    private const int Rows = 16;
    private byte[]? previous;
    private long scannedAt;

    public void Clear() => previous = null;

    public bool ShouldRead(PixelFrame frame, long now, long forceAfter)
    {
        frame.Validate();
        if (previous is not null && now - scannedAt < 140) return false;
        var samples = new byte[Columns * Rows];
        var difference = 0;
        var changedPixels = 0;
        for (var row = 0; row < Rows; row++)
        for (var column = 0; column < Columns; column++)
        {
            var offset = (((row * 2 + 1) * frame.Height / (Rows * 2)) * frame.Width +
                (column * 2 + 1) * frame.Width / (Columns * 2)) * 4;
            var brightness = (byte)((frame.Bgra[offset] + 2 * frame.Bgra[offset + 1] + frame.Bgra[offset + 2]) / 4);
            var index = row * Columns + column;
            samples[index] = brightness;
            if (previous is null) continue;
            var delta = Math.Abs(brightness - previous[index]);
            difference += delta;
            if (delta >= 32) changedPixels++;
        }
        if (previous is not null && now - scannedAt < forceAfter &&
            changedPixels < 9 && difference < samples.Length * 4) return false;
        previous = samples;
        scannedAt = now;
        return true;
    }
}
