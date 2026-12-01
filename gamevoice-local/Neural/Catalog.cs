// SPDX-License-Identifier: GPL-3.0-only
using System.Text.Json;

namespace GameVoice.Neural;

public sealed record KokoroVoice(string Id, int Speaker, string Name, string Accent, string Gender)
{
    public override string ToString() => $"{Name} · {Accent} · {Gender} · Kokoro";
}

public static class KokoroCatalog
{
    public const string DefaultVoice = "kokoro:af_heart";
    public static IReadOnlyList<KokoroVoice> Voices { get; } =
        Array.AsReadOnly(Load<KokoroVoice[]>("VOICE_INVENTORY.json"));

    public static KokoroVoice? Find(string? id) =>
        Voices.FirstOrDefault(voice => voice.Id.Equals(id, StringComparison.Ordinal));

    internal static T Load<T>(string name)
    {
        using var stream = typeof(KokoroCatalog).Assembly.GetManifestResourceStream("Neural." + name)
            ?? throw new InvalidDataException("Missing embedded Kokoro metadata.");
        return JsonSerializer.Deserialize<T>(stream)
            ?? throw new InvalidDataException("Invalid embedded Kokoro metadata.");
    }
}
