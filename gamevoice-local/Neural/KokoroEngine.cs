// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;

namespace GameVoice.Neural;

public sealed class KokoroEngine : IDisposable
{
    private const int SampleRate = 24_000;
    private readonly object gate = new();
    private nint tts;

    public KokoroEngine(string assets, int threads, KokoroPrecision precision = KokoroPrecision.Float32)
    {
        if (threads is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(threads));
        if (!Enum.IsDefined(precision)) throw new ArgumentOutOfRangeException(nameof(precision));
        assets = Path.GetFullPath(assets);
        Assets.VerifyModel(assets, precision);
        Native.Bind(assets);
        var directory = Path.Combine(assets, "kokoro");
        var config = new Native.TtsConfig
        {
            Model = new Native.ModelConfig
            {
                Threads = threads,
                Provider = "cpu",
                Kokoro = new Native.KokoroConfig
                {
                    Model = Path.Combine(directory, precision == KokoroPrecision.Float32 ? "model.onnx" : "model.int8.onnx"),
                    Voices = Path.Combine(directory, "voices.bin"),
                    Tokens = Path.Combine(directory, "tokens.txt"),
                    DataDirectory = Path.Combine(directory, "espeak-ng-data"),
                    Language = "en-us",
                    LengthScale = 1
                }
            },
            MaxSentences = 1,
            SilenceScale = 0.2f
        };
        tts = Native.Create(ref config);
        if (tts == 0) throw new InvalidOperationException("Sherpa-ONNX could not load Kokoro.");
        if (Native.SampleRate(tts) != SampleRate || Native.Speakers(tts) != 54)
        {
            Dispose();
            throw new InvalidDataException("Unexpected Kokoro sample rate or voice inventory.");
        }
    }

    public float[] Synthesize(string text, string voiceId, float speed, CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1600 || text.Contains('\0') ||
            !float.IsFinite(speed) || speed is < 0.5f or > 2.0f) throw new ArgumentException("Invalid Kokoro request.");
        var voice = KokoroCatalog.Find(voiceId) ?? throw new ArgumentException("Unknown Kokoro voice.");
        // eSpeak's input can have markup delimiters. Treat OCR and preview as text only.
        text = text.Replace('<', ' ').Replace('>', ' ');
        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            ObjectDisposedException.ThrowIf(tts == 0, this);
            var config = new Native.GenerationConfig
            {
                Speed = speed, Speaker = voice.Speaker, SilenceScale = 0.2f,
                Extra = voice.Accent == "British English" ? """{"lang":"en"}""" : """{"lang":"en-us"}"""
            };
            var ptr = Native.Generate(tts, text, ref config, (_, _, _, _) => token.IsCancellationRequested ? 0 : 1, 0);
            try
            {
                token.ThrowIfCancellationRequested();
                if (ptr == 0) throw new InvalidOperationException("Kokoro produced no audio.");
                var audio = Marshal.PtrToStructure<Native.Audio>(ptr);
                if (audio.Rate != SampleRate || audio.Count is < 1 or > SampleRate * 180 || audio.Samples == 0)
                    throw new InvalidDataException("Unexpected Kokoro audio format or duration.");
                var samples = new float[audio.Count];
                Marshal.Copy(audio.Samples, samples, 0, samples.Length);
                if (Array.Exists(samples, sample => !float.IsFinite(sample)))
                    throw new InvalidDataException("Nonfinite Kokoro audio.");
                return samples;
            }
            finally { if (ptr != 0) Native.DestroyAudio(ptr); }
        }
    }

    public static byte[] ToWave(float[] samples, int volume)
    {
        if (samples.Length is < 1 or > SampleRate * 180 || volume is < 0 or > 100)
            throw new ArgumentException("Invalid WAV request.");
        using var output = new MemoryStream(44 + samples.Length * 2);
        using var writer = new BinaryWriter(output);
        writer.Write("RIFF"u8); writer.Write(36 + samples.Length * 2); writer.Write("WAVEfmt "u8);
        writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
        writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
        writer.Write("data"u8); writer.Write(samples.Length * 2);
        foreach (var sample in samples)
            writer.Write((short)Math.Round(Math.Clamp(sample, -1, 1) * 32767 * (volume / 100f)));
        return output.ToArray();
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (tts != 0) Native.Destroy(tts);
            tts = 0;
        }
    }
}
