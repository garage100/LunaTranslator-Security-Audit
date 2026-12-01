// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.Text.Json;
using GameVoice.Neural;

internal static class EngineTests
{
    private const int SampleRate = 24_000;
    private static readonly (string File, string Voice, float Speed, string Text)[] Cases =
    [
        ("01-american-female", "kokoro:af_heart", 1, "The gate is open. Stay close, and watch the road."),
        ("02-american-male", "kokoro:am_michael", 1, "Did you hear that? It came from across the river!"),
        ("03-british-female", "kokoro:bf_emma", 1, "Leave the lantern by the glass door. I will be back before dawn."),
        ("04-british-male", "kokoro:bm_george", 1, "The guard passed through the last courtyard. Follow the path, and mind the steep stairs."),
        ("05-long-narration", "kokoro:bf_emma", 1, "The old tower stood above the village. Every window was dark except one. A small radio whispered from the attic, and a light moved across the far wall. We waited until the patrol went past, then crossed the bridge together."),
        ("06-short-fast-change", "kokoro:am_liam", 1, "Look out!"),
        ("07-speed-slower", "kokoro:af_bella", .8f, "We can make it through the gate before it closes."),
        ("08-speed-faster", "kokoro:af_bella", 1.25f, "We can make it through the gate before it closes."),
        ("09-new-scene", "kokoro:bm_lewis", 1, "A new passage! This way, quickly.")
    ];

    public static void Run(string assets, string output, KokoroPrecision precision, int threads)
    {
        Directory.CreateDirectory(output);
        using var process = Process.GetCurrentProcess();
        var start = Stopwatch.StartNew();
        using var engine = new KokoroEngine(assets, threads, precision);
        var loadMs = start.Elapsed.TotalMilliseconds;
        var rows = new List<object>();
        var clips = new Dictionary<string, float[]>();
        var catalog = KokoroCatalog.Voices;
        if (catalog.Count != 28 || catalog.Select(voice => voice.Id).Distinct().Count() != 28)
            throw new InvalidDataException("Expected 28 distinct English voices.");

        foreach (var (file, voice, speed, text) in Cases)
        {
            var cpu = process.TotalProcessorTime;
            start.Restart();
            var samples = engine.Synthesize(text, voice, speed);
            var elapsed = start.Elapsed.TotalMilliseconds;
            var cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds;
            var seconds = samples.Length / (double)SampleRate;
            var rms = CheckAudio(samples);
            clips.Add(file, samples);
            File.WriteAllBytes(Path.Combine(output, file + ".wav"), KokoroEngine.ToWave(samples, 90));
            rows.Add(new { file, voice, speed, text, seconds, rms, elapsed, cpuMs,
                realTimeFactor = elapsed / (seconds * 1000.0), cpuPercent = 100 * cpuMs / elapsed });
        }

        if (clips["07-speed-slower"].Length <= clips["08-speed-faster"].Length)
            throw new InvalidDataException("Speech speed did not change duration in the expected direction.");
        var exchange = clips["01-american-female"].Concat(new float[SampleRate / 3])
            .Concat(clips["02-american-male"]).Concat(new float[SampleRate / 3])
            .Concat(clips["03-british-female"]).ToArray();
        File.WriteAllBytes(Path.Combine(output, "10-multiple-characters.wav"), KokoroEngine.ToWave(exchange, 90));

        foreach (var voice in catalog)
            CheckAudio(engine.Synthesize("The gates are open!", voice.Id, 1));

        using (var cts = new CancellationTokenSource())
        {
            cts.CancelAfter(TimeSpan.FromMilliseconds(20));
            try
            {
                engine.Synthesize(Cases[4].Text, "kokoro:bf_emma", .8f, cts.Token);
                throw new InvalidDataException("Cancelled Kokoro audio reached the caller.");
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
        }

        CheckAudio(engine.Synthesize("The new scene is ready.", "kokoro:am_liam", 1));
        VerifyCorruptionRejected(assets, threads, precision, "tokens.txt");
        VerifyCorruptionRejected(assets, threads, precision, precision == KokoroPrecision.Float32 ? "model.onnx" : "model.int8.onnx");

        process.Refresh();
        var metrics = JsonSerializer.Serialize(new { precision = precision.ToString(), threads, loadMs,
            peakBytes = process.PeakWorkingSet64, voicesVerified = catalog.Count, cases = rows },
            new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(output, "metrics.json"), metrics);
        Console.WriteLine($"PASS {precision}: {Cases.Length} samples and {catalog.Count} English voices, cancellation, corruption and tempo.");
    }

    private static void VerifyCorruptionRejected(string assets, int threads, KokoroPrecision precision, string name)
    {
        var path = Path.Combine(assets, "kokoro", name);
        int original;
        using (var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            original = file.ReadByte();
            file.Position = 0;
            file.WriteByte((byte)(original ^ 1));
        }
        try
        {
            using var suspect = new KokoroEngine(assets, threads, precision);
            throw new Exception("Corrupted assets were accepted.");
        }
        catch (InvalidDataException error) when (error.Message.Contains(name, StringComparison.Ordinal)) { }
        finally
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None);
            file.WriteByte((byte)original);
        }
    }

    private static double CheckAudio(float[] samples)
    {
        if (samples.Length < SampleRate / 5 || samples.Length > SampleRate * 60)
            throw new InvalidDataException("Unexpected test sample length.");
        var rms = Math.Sqrt(samples.Average(value => (double)value * value));
        if (!double.IsFinite(rms) || rms is < 0.001 or > 0.7)
            throw new InvalidDataException("Silent or invalid synthesized speech.");
        return rms;
    }
}
