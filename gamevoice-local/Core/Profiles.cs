// SPDX-License-Identifier: GPL-3.0-only
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GameVoice;

public enum VoiceRole { Male, Female, Narrator, Unknown }

public sealed record Region(double X, double Y, double Width, double Height)
{
    [JsonIgnore]
    public bool IsValid => double.IsFinite(X) && double.IsFinite(Y) &&
        double.IsFinite(Width) && double.IsFinite(Height) &&
        X >= 0 && Y >= 0 && Width > 0 && Height > 0 &&
        X + Width <= 1.000000001 && Y + Height <= 1.000000001;
}

public sealed record CharacterVoice(string Name, VoiceRole Role, string[] Aliases,
    string? VoiceId = null, int? Rate = null, int? Volume = null);

public sealed class Profile
{
    public string Name { get; set; } = "New game";
    public string WindowTitle { get; set; } = "";
    public Region? Dialogue { get; set; }
    public Region? Speaker { get; set; }
    public Region? Portrait { get; set; }
    public VoiceRole Fallback { get; set; } = VoiceRole.Unknown;
    public Dictionary<VoiceRole, string> Voices { get; set; } = [];
    public Dictionary<VoiceRole, string> LegacyVoices { get; set; } = [];
    public List<CharacterVoice> Characters { get; set; } = [];
    public int Rate { get; set; }
    public int Volume { get; set; } = 80;
    public bool Interrupt { get; set; } = true;
    public bool Hotkeys { get; set; }
    public string? SapiFallbackVoiceId { get; set; }
    public int KokoroThreads { get; set; } = 2;
    public string PreviewText { get; set; } = "Listen carefully. I heard footsteps beyond the gate.";
    public int StabilizationMs { get; set; } = 850;

    public static string Normalize(string? input) =>
        Regex.Replace((input ?? "").Trim().TrimEnd(':', '：'), @"\s+", " ").Trim();

    public CharacterVoice? Find(string? rawName)
    {
        var name = Normalize(rawName);
        if (name.Length == 0) return null;
        return Characters.FirstOrDefault(character =>
            string.Equals(Normalize(character.Name), name, StringComparison.OrdinalIgnoreCase) ||
            character.Aliases.Any(alias => string.Equals(Normalize(alias), name, StringComparison.OrdinalIgnoreCase)));
    }

    public VoiceRole RoleFor(string? rawName) => Find(rawName)?.Role ?? Fallback;

    public void SetCharacter(string name, VoiceRole role, string[]? aliases = null)
    {
        var existing = Find(name);
        SetCharacter(name, role, aliases ?? existing?.Aliases ?? [], existing?.VoiceId,
            existing?.Rate, existing?.Volume);
    }

    public void SetCharacter(string name, VoiceRole role, string[] aliases, string? voiceId, int? rate, int? volume)
    {
        name = Normalize(name);
        var existing = Find(name);
        var next = new CharacterVoice(existing?.Name ?? name, role, aliases, voiceId, rate, volume);
        var index = existing is null ? Characters.Count : Characters.IndexOf(existing);
        var replacement = new List<CharacterVoice>(Characters);
        if (index == replacement.Count) replacement.Add(next);
        else replacement[index] = next;
        ValidateCharacters(replacement);
        Characters = replacement;
    }

    public void Validate()
    {
        ValidateLabel(Name, 80);
        if (WindowTitle is null || WindowTitle.Length > 256 || WindowTitle.Any(char.IsControl))
            throw new InvalidDataException("Invalid saved window title.");
        if (new[] { Dialogue, Speaker, Portrait }.Any(roi => roi is not null && !roi.IsValid))
            throw new InvalidDataException("Invalid capture region.");
        if (!Enum.IsDefined(Fallback) || Rate is < -5 or > 5 || Volume is < 0 or > 100 ||
            StabilizationMs is < 350 or > 3000 || KokoroThreads is < 1 or > 4 ||
            string.IsNullOrWhiteSpace(PreviewText) || PreviewText.Length > 320 || PreviewText.Any(char.IsControl))
            throw new InvalidDataException("Voice or timing settings are out of range.");
        if (SapiFallbackVoiceId is { } fallback && (fallback.Length is < 6 or > 512 ||
            !fallback.StartsWith("SAPI:", StringComparison.Ordinal) || fallback.Any(char.IsControl)))
            throw new InvalidDataException("Invalid SAPI fallback voice.");
        ValidateVoiceMap(Voices);
        ValidateVoiceMap(LegacyVoices);
        ValidateCharacters(Characters);
    }

    private static void ValidateVoiceMap(Dictionary<VoiceRole, string>? map)
    {
        if (map is null || map.Count > 4 || map.Any(pair =>
            !Enum.IsDefined(pair.Key) || string.IsNullOrWhiteSpace(pair.Value) ||
            pair.Value.Length > 512 || pair.Value.Any(char.IsControl)))
            throw new InvalidDataException("Invalid voice selection.");
    }

    private static void ValidateCharacters(List<CharacterVoice>? characters)
    {
        if (characters is null || characters.Count > 256)
            throw new InvalidDataException("A profile supports up to 256 characters.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var character in characters)
        {
            if (character is null || !Enum.IsDefined(character.Role) ||
                character.Role == VoiceRole.Unknown || character.Aliases is null ||
                character.Aliases.Length > 16 || character.Rate is < -5 or > 5 ||
                character.Volume is < 0 or > 100 || (character.VoiceId is { } id &&
                (id.Length is < 8 or > 40 || !id.StartsWith("kokoro:", StringComparison.Ordinal) ||
                 id[7..].Any(ch => !(char.IsAsciiLetterLower(ch) || ch == '_')))))
                throw new InvalidDataException("Invalid character mapping.");
            foreach (var label in character.Aliases.Prepend(character.Name))
            {
                ValidateLabel(label, 80);
                if (!names.Add(Normalize(label)))
                    throw new InvalidDataException("Character names and aliases must be unique.");
            }
        }
    }

    private static void ValidateLabel(string? label, int max)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Length > max ||
            label.Any(char.IsControl) || Normalize(label).Length == 0)
            throw new InvalidDataException("Invalid or missing name.");
    }
}

public sealed class ProfileStore(string path)
{
    private const int MaxBytes = 2 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 12,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<VoiceRole>(allowIntegerValues: false) }
    };

    private sealed record Document(int Version, List<Profile> Profiles);

    // A second parse rejects duplicate keys that would otherwise be last-one-wins.
    public List<Profile> Load()
    {
        if (!File.Exists(path)) return [];
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaxBytes) throw new InvalidDataException("Profile file exceeds 2 MiB.");
        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        using var parsed = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 12 });
        RejectDuplicateKeys(parsed.RootElement);
        var document = JsonSerializer.Deserialize<Document>(bytes, Options);
        if (document is null || document.Version is not (1 or 2))
            throw new InvalidDataException("Unknown profile version.");
        Validate(document.Profiles);
        if (document.Version == 1)
        {
            var previous = parsed.RootElement.GetProperty("Profiles");
            for (var index = 0; index < document.Profiles.Count; index++)
            {
                var profile = document.Profiles[index];
                profile.LegacyVoices = new Dictionary<VoiceRole, string>(profile.Voices);
                if (!previous[index].TryGetProperty("Fallback", out _)) profile.Fallback = VoiceRole.Narrator;
                if (!previous[index].TryGetProperty("Interrupt", out _)) profile.Interrupt = false;
            }
        }
        return document.Profiles;
    }

    public void Save(List<Profile> profiles)
    {
        Validate(profiles);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new Document(2, profiles), Options);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("Profile file exceeds 2 MiB.");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static void Validate(List<Profile>? profiles)
    {
        if (profiles is null || profiles.Count > 32) throw new InvalidDataException("Too many profiles.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in profiles)
        {
            if (profile is null) throw new InvalidDataException("Missing profile.");
            profile.Validate();
            if (!seen.Add(profile.Name.Trim())) throw new InvalidDataException("Duplicate profile name.");
        }
    }

    private static void RejectDuplicateKeys(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray()) RejectDuplicateKeys(item);
        }
        if (value.ValueKind == JsonValueKind.Object)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in value.EnumerateObject())
            {
                if (!seen.Add(property.Name)) throw new InvalidDataException("Duplicate JSON property.");
                RejectDuplicateKeys(property.Value);
            }
        }
    }
}
