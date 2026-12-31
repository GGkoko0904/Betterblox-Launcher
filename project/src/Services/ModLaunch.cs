using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace BetterBlox.Services;

// Keep only the files needed to resume a normal Play, even if the launcher exits.
internal static class ModLaunch
{
    private record Entry(string Relative, string? OriginalHash);
    private static string Snapshot(string dir) =>
        Path.Combine(Path.GetDirectoryName(BuiltinMods.BackupRoot)!, "Suspended", Path.GetFileName(dir));

    private static string Under(string root, string relative)
    {
        var path = Path.GetFullPath(Path.Combine(root, relative));
        if (Path.IsPathRooted(relative) || !path.StartsWith(Path.TrimEndingDirectorySeparator(root) +
            Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Invalid mod backup path.");
        return path;
    }

    private static string? Hash(string path)
    {
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static void Replace(string? source, string destination)
    {
        if (source == null) { File.Delete(destination); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.Copy(source, temp);
            File.Move(temp, destination, true);
        }
        finally { File.Delete(temp); }
    }

    internal static bool IsSuspended(string dir) => File.Exists(Path.Combine(Snapshot(dir), "pending.json"));

    internal static void Resume(string dir)
    {
        var folder = Snapshot(dir);
        var index = Path.Combine(folder, "pending.json");
        if (!File.Exists(index)) return;
        var entries = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(index))
            ?? throw new InvalidDataException("Could not read the saved mod list.");
        foreach (var item in entries)
        {
            var target = Under(dir, item.Relative);
            // Respect edits made from the mod library after playing without mods.
            if (Hash(target) == item.OriginalHash)
                Replace(Under(Path.Combine(folder, "files"), item.Relative), target);
        }
        File.Delete(index);
        Directory.Delete(folder, true);
    }

    internal static void Suspend(string dir)
    {
        string version = Path.GetFileName(dir);
        string backups = Path.GetDirectoryName(BuiltinMods.BackupRoot)!;
        string assets = Path.Combine(backups, "AssetMods", version);
        string manifest = Path.Combine(assets, ".betterblox-installed.txt");
        var originals = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(manifest))
        {
            foreach (var path in File.ReadLines(manifest))
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                var file = Under(assets, path);
                originals[path] = File.Exists(file) ? file : null;
            }
        }

        string builtin = Path.Combine(BuiltinMods.BackupRoot, version);
        if (Directory.Exists(builtin))
        {
            foreach (string file in Directory.EnumerateFiles(builtin, "*", SearchOption.AllDirectories))
                originals[Path.GetRelativePath(builtin, file)] = file;
        }
        foreach (string name in ModService.CursorFileNames)
        {
            string file = Path.Combine(backups, "Cursors", name);
            if (File.Exists(file))
                originals[Path.Combine("content", "textures", "Cursors", "KeyboardMouse", name)] = file;
        }

        var folder = Snapshot(dir);
        var index = Path.Combine(folder, "pending.json");
        var entries = File.Exists(index)
            ? JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(index)) ?? throw new InvalidDataException("Invalid mod list.")
            : new List<Entry>();
        var changes = new List<(string? Source, string Target)>();
        foreach (var (relative, original) in originals)
        {
            var target = Under(dir, relative);
            if (!File.Exists(target)) continue;
            var hash = original == null ? null : Hash(original);
            if (Hash(target) == hash) continue;
            Replace(target, Under(Path.Combine(folder, "files"), relative));
            entries.RemoveAll(e => string.Equals(e.Relative, relative, StringComparison.OrdinalIgnoreCase));
            entries.Add(new Entry(relative, hash));
            changes.Add((original, target));
        }
        if (changes.Count == 0) return;
        // Commit the recovery list before touching any live file.
        File.WriteAllText(index + ".tmp", JsonSerializer.Serialize(entries));
        File.Move(index + ".tmp", index, true);
        foreach (var (source, target) in changes) Replace(source, target);
    }
}
