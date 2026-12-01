// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Concurrent;
using GameVoice;

if (args is ["--kokoro", var assets, var output, var precision, var threads])
{
    EngineTests.Run(assets, output, Enum.Parse<GameVoice.Neural.KokoroPrecision>(precision),
        int.Parse(threads, System.Globalization.CultureInfo.InvariantCulture));
    return;
}

var tests = new (string Name, Func<Task> Run)[]
{
    ("BGRA bounds and image-change gating", ImageGate),
    ("Progressive OCR, stable emission and case duplicate", Progressive),
    ("Configured local speaker aliases and fallback", Speaker),
    ("Pause and sustained blank duplicate handling", Reset),
    ("Profile save, load and atomic replacement", RoundTrip),
    ("Malformed, oversized and duplicate profile rejection", InvalidProfiles),
    ("Bounded FIFO, interrupt and drain", Queue),
    ("Stale waiting dialogue replacement", ReplaceWaiting),
    ("Version 1 profile migration and voice-specific settings", Migrate),
    ("Explicit fallback and cancelled requests", Fallback),
};
foreach (var test in tests)
{
    await test.Run();
    Console.WriteLine($"PASS {test.Name}");
}
Console.WriteLine($"{tests.Length}/{tests.Length} passed");

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected [{expected}], got [{actual}].");
}

static void Throws<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}.");
}

static PixelFrame Sample(byte shade)
{
    var bitmap = new byte[64 * 32 * 4];
    // Synthetic dialogue area: two stencilled segments against dark pixels.
    for (var y = 8; y < 25; y++)
    for (var x = 4; x < 58; x++)
    {
        if (x % 5 == 0 || y % 7 == 0) continue;
        var at = (y * 64 + x) * 4;
        bitmap[at] = bitmap[at + 1] = bitmap[at + 2] = shade;
    }
    bitmap[0] = shade; // Identifier for the mock engine.
    return new PixelFrame(64, 32, bitmap);
}

static async Task ImageGate()
{
    var reader = new MockOcr();
    var session = new RecognitionSession(reader);
    var profile = new Profile();
    var first = Sample(20);
    Throws<ArgumentException>(() => (first with { Width = 5000 }).Validate());
    await session.ObserveAsync(first, null, profile, 0, default);
    await session.ObserveAsync(Sample(21), null, profile, 225, default);
    Equal(1, session.OcrCalls);
    await session.ObserveAsync(Sample(110), null, profile, 450, default);
    Equal(2, session.OcrCalls);
    await session.ObserveAsync(Sample(110), null, profile, 1900, default);
    Equal(3, session.OcrCalls);
}

static async Task Progressive()
{
    var mock = new MockOcr((30, "We sh"), (125, "We should"), (250, "  We   should leave. "), (10, "we should leave."));
    var session = new RecognitionSession(mock);
    var profile = new Profile();
    Equal<Dialogue?>(null, await session.ObserveAsync(Sample(30), null, profile, 0, default));
    Equal<Dialogue?>(null, await session.ObserveAsync(Sample(125), null, profile, 225, default));
    var final = Sample(250);
    Equal<Dialogue?>(null, await session.ObserveAsync(final, null, profile, 450, default));
    Equal<Dialogue?>(null, await session.ObserveAsync(final, null, profile, 1125, default));
    Equal("We should leave.", (await session.ObserveAsync(final, null, profile, 1350, default))?.Text);
    var same = Sample(10);
    Equal<Dialogue?>(null, await session.ObserveAsync(same, null, profile, 1575, default));
    Equal<Dialogue?>(null, await session.ObserveAsync(same, null, profile, 2475, default));
}

static async Task Speaker()
{
    var profile = new Profile { Fallback = VoiceRole.Unknown };
    profile.SetCharacter("Captain", VoiceRole.Female, ["Cap"]);
    Equal(VoiceRole.Female, profile.RoleFor(" cap："));
    Equal(VoiceRole.Unknown, profile.RoleFor("Other"));
    profile.SetCharacter("Cap", VoiceRole.Male);
    Equal("Captain", profile.Characters.Single().Name);
    Equal(VoiceRole.Male, profile.RoleFor("cap"));
    Throws<InvalidDataException>(() => profile.SetCharacter("Other", VoiceRole.Female, ["CAP"]));
    var mock = new MockOcr((100, "Cap:"), (200, "Follow me."));
    var session = new RecognitionSession(mock);
    await session.ObserveAsync(Sample(200), Sample(100), profile, 0, default);
    var first = await session.ObserveAsync(Sample(200), Sample(100), profile, 900, default);
    Equal(new Dialogue("Follow me.", "Cap", VoiceRole.Male), first);
}

static async Task Reset()
{
    var line = Sample(200);
    var blank = Sample(0);
    var mock = new MockOcr((200, "Wait."));
    var session = new RecognitionSession(mock);
    var profile = new Profile();
    await session.ObserveAsync(line, null, profile, 0, default);
    Equal("Wait.", (await session.ObserveAsync(line, null, profile, 900, default))?.Text);
    session.Pause();
    await session.ObserveAsync(line, null, profile, 1800, default);
    Equal<Dialogue?>(null, await session.ObserveAsync(line, null, profile, 2700, default));
    await session.ObserveAsync(blank, null, profile, 2925, default);
    await session.ObserveAsync(blank, null, profile, 3825, default);
    await session.ObserveAsync(line, null, profile, 4050, default);
    Equal("Wait.", (await session.ObserveAsync(line, null, profile, 4950, default))?.Text);
    Equal(1, session.SceneEpoch);
}

static Task RoundTrip() => InTemporaryDirectory((path, store) =>
{
    var profile = new Profile { Name = "Mock adventure", Dialogue = new Region(.1, .5, .8, .4), Rate = -2 };
    profile.SetCharacter("Avery", VoiceRole.Female, ["Av"]);
    store.Save([profile]);
    Equal("Mock adventure", store.Load().Single().Name);
    Equal(new Region(.1, .5, .8, .4), store.Load().Single().Dialogue);
    Equal(VoiceRole.Female, store.Load().Single().RoleFor("AV"));
    profile.Volume = 41;
    store.Save([profile]);
    Equal(41, store.Load().Single().Volume);
    Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
});

static Task InvalidProfiles() => InTemporaryDirectory((path, store) =>
{
    Throws<InvalidDataException>(() => store.Save([new Profile { Dialogue = new Region(0, 0, 1, 2) }]));
    Throws<InvalidDataException>(() => store.Save([new Profile { Rate = 42 }]));
    Throws<InvalidDataException>(() => store.Save([new Profile(), new Profile()]));
    File.WriteAllText(path, """{"Version":1,"Profiles":[{"Unexpected":"text"}]}""");
    Throws<System.Text.Json.JsonException>(() => store.Load());
    File.WriteAllText(path, """{"Version":1,"Version":1,"Profiles":[]}""");
    Throws<InvalidDataException>(() => store.Load());
    File.WriteAllText(path, """{"Version":3,"Profiles":[]}""");
    Throws<InvalidDataException>(() => store.Load());
    File.WriteAllText(path, new string(' ', 2_100_000));
    Throws<InvalidDataException>(() => store.Load());
});

static Task InTemporaryDirectory(Action<string, ProfileStore> run)
{
    var directory = Directory.CreateTempSubdirectory("gamevoice-test-");
    try
    {
        var path = Path.Combine(directory.FullName, "profiles.json");
        run(path, new ProfileStore(path));
    }
    finally { directory.Delete(recursive: true); }
    return Task.CompletedTask;
}

static async Task Queue()
{
    var engine = new MockSpeech();
    var diagnostics = new ConcurrentQueue<string>();
    await using var queue = new SpeechQueue(engine, diagnostics.Enqueue);
    SpeechRequest Request(string text) => new(text, null, 0, 75);
    Equal(true, queue.Enqueue(Request("First")));
    await engine.Started.WaitAsync(TimeSpan.FromSeconds(3));
    for (var i = 0; i < 5; i++) Equal(true, queue.Enqueue(Request($"Pending {i}")));
    Equal(5, queue.Pending);
    Equal(false, queue.Enqueue(Request("Overflow")));
    Equal(true, queue.Enqueue(Request("Replacement"), interrupt: true));
    await engine.Replacement.WaitAsync(TimeSpan.FromSeconds(3));
    Equal("First|Replacement", string.Join("|", engine.Played));
    Equal(0, queue.Pending);
    Equal(true, diagnostics.Contains("Speech interrupted"));
    queue.Stop();
    Equal(0, queue.Pending);
    await queue.DisposeAsync();
    Equal(false, queue.Enqueue(Request("Closed")));
}

static Task Migrate() => InTemporaryDirectory((path, store) =>
{
    File.WriteAllText(path, """
        {"Version":1,"Profiles":[{"Name":"Legacy game","WindowTitle":"Window title","Rate":-2,"Volume":63,
        "Fallback":"Narrator","Voices":{"Female":"OneCore:legacy","Male":"SAPI:legacy"},
        "Characters":[{"Name":"Captain","Role":"Female","Aliases":["Cap"]}]}]}
        """);
    var profiles = store.Load();
    var profile = profiles.Single();
    Equal("Legacy game", profile.Name);
    Equal("Window title", profile.WindowTitle);
    Equal(-2, profile.Rate);
    Equal(63, profile.Volume);
    Equal(2, profile.KokoroThreads);
    Equal("OneCore:legacy", profile.Voices[VoiceRole.Female]);
    Equal(VoiceRole.Narrator, profile.Fallback);
    Equal(VoiceRole.Female, profile.Find("Cap")!.Role);
    profile.SetCharacter("Captain", VoiceRole.Female, ["Cap"], "kokoro:bf_emma", 3, 54);
    store.Save(profiles);
    var restored = store.Load().Single();
    Equal("kokoro:bf_emma", restored.Find("Cap")!.VoiceId);
    Equal(3, restored.Find("Cap")!.Rate);
    Equal(54, restored.Find("Cap")!.Volume);
    Equal("SAPI:legacy", restored.Voices[VoiceRole.Male]);
    Equal("OneCore:legacy", restored.LegacyVoices[VoiceRole.Female]);
    Equal(false, restored.Interrupt);
});

static async Task ReplaceWaiting()
{
    var player = new MockSpeech();
    await using var queue = new SpeechQueue(player, _ => { });
    queue.Enqueue(new SpeechRequest("First", null, 0, 80));
    await player.Started.WaitAsync(TimeSpan.FromSeconds(3));
    queue.Enqueue(new SpeechRequest("Stale scene", null, 0, 80));
    queue.Enqueue(new SpeechRequest("Replacement", null, 0, 80), replaceWaiting: true);
    Equal(1, queue.Pending);
    queue.Enqueue(new SpeechRequest("Replacement", null, 0, 80), interrupt: true);
    await player.Replacement.WaitAsync(TimeSpan.FromSeconds(3));
    Equal("First|Replacement", string.Join("|", player.Played));
}

static async Task Fallback()
{
    var alternate = new CountingSpeech();
    var log = new List<string>();
    var failing = new CountingSpeech(true);
    var engine = new FallbackSpeech(failing, alternate, log.Add);
    var request = new SpeechRequest("Speak locally", "kokoro:bf_emma", 0, 80);
    await engine.SpeakAsync(request, default);
    Equal(1, failing.Calls);
    Equal(1, alternate.Calls);
    Equal(true, log.Single().Contains("local SAPI fallback"));
    using var cts = new CancellationTokenSource();
    cts.Cancel();
    try { await engine.SpeakAsync(request, cts.Token); }
    catch (OperationCanceledException) { }
    Equal(1, alternate.Calls);
    await new FallbackSpeech(new CountingSpeech(), alternate, log.Add).SpeakAsync(request, default);
    Equal(1, alternate.Calls);
}

sealed class CountingSpeech(bool fail = false) : ILocalSpeech
{
    public int Calls { get; private set; }
    public Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        Calls++;
        if (fail) throw new InvalidDataException("Model hash mismatch.");
        return Task.CompletedTask;
    }
}

sealed class MockOcr(params (byte Marker, string Result)[] values) : ITextRecognizer
{
    private readonly Dictionary<byte, string> script = values.ToDictionary(x => x.Marker, x => x.Result);
    public ValueTask<string> ReadAsync(PixelFrame frame, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(script.GetValueOrDefault(frame.Bgra[0], ""));
    }
}

sealed class MockSpeech : ILocalSpeech
{
    private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource replacement = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Started => started.Task;
    public Task Replacement => replacement.Task;
    public ConcurrentQueue<string> Played { get; } = new();
    public async Task SpeakAsync(SpeechRequest request, CancellationToken token)
    {
        Played.Enqueue(request.Text);
        if (request.Text == "First")
        {
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        }
        if (request.Text == "Replacement") replacement.TrySetResult();
    }
}
