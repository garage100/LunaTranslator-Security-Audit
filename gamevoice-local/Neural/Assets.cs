// SPDX-License-Identifier: GPL-3.0-only
using System.Security.Cryptography;

namespace GameVoice.Neural;

public enum KokoroPrecision { Float32, Int8 }

internal static class Assets
{
    private sealed record Pin(string Path, long Bytes, string Sha256);
    private static readonly Pin[] Pins = KokoroCatalog.Load<Pin[]>("AssetHashes.json");

    public static void VerifyModel(string root, KokoroPrecision precision)
    {
        var selected = precision == KokoroPrecision.Float32 ? "model.onnx" : "model.int8.onnx";
        var expected = Pins.Where(pin => pin.Path.StartsWith("kokoro/", StringComparison.Ordinal) &&
            (pin.Path != "kokoro/model.onnx" && pin.Path != "kokoro/model.int8.onnx" ||
             pin.Path == "kokoro/" + selected)).ToArray();
        if (expected.Length < 4) throw new InvalidDataException("Invalid embedded model pins.");
        Verify(root, expected);
        var directory = Path.Combine(root, "kokoro", "espeak-ng-data");
        var data = expected.Where(pin => pin.Path.StartsWith("kokoro/espeak-ng-data/", StringComparison.Ordinal))
            .Select(pin => Path.GetFullPath(Path.Combine(root, pin.Path))).ToHashSet(StringComparer.Ordinal);
        VerifyTree(directory, data);
    }

    public static void VerifyNative(string root, string platform)
    {
        var expected = Pins.Where(pin => pin.Path.StartsWith($"native/{platform}/", StringComparison.Ordinal)).ToArray();
        if (expected.Length < 2) throw new InvalidDataException("Invalid embedded runtime pins.");
        Verify(root, expected);
        VerifyTree(Path.Combine(root, "native", platform), expected.Select(pin =>
            Path.GetFullPath(Path.Combine(root, pin.Path))).ToHashSet(StringComparer.Ordinal));
    }

    private static void VerifyTree(string directory, HashSet<string> remaining)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Reparse point in verified asset directory.");
            if ((attributes & FileAttributes.Directory) != 0)
            {
                if (!remaining.Any(path => path.StartsWith(entry + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
                    throw new InvalidDataException("Unexpected asset directory.");
                VerifyTree(entry, remaining);
            }
            else if (!remaining.Remove(entry)) throw new InvalidDataException("Unexpected verified-directory asset.");
        }
    }

    private static void Verify(string root, IEnumerable<Pin> entries)
    {
        foreach (var pin in entries)
        {
            var path = Path.Combine(root, pin.Path);
            for (var item = path; item.Length > root.Length; item = Path.GetDirectoryName(item)!)
            {
                if ((File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Reparse point in asset path.");
            }
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length != pin.Bytes ||
                !CryptographicOperations.FixedTimeEquals(SHA256.HashData(stream), Convert.FromHexString(pin.Sha256)))
                throw new InvalidDataException($"Unexpected size or SHA256 for {pin.Path}.");
        }
    }
}
