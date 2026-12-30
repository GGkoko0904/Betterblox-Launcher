using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using BetterBlox.Models;

namespace BetterBlox.Services;

// Свой звук смерти, свои звуки и свой шрифт
public static class UserMods
{
    private static string BackupRoot => BuiltinMods.BackupRoot;

    /// <summary>Возвращает оригиналы, затем накладывает всё включённое.</summary>
    public static void Apply(LauncherSettings s)
    {
        foreach (var dir in BuiltinMods.VersionDirs(s))
        {
            Restore(dir, Path.Combine("content", "sounds"));
            Restore(dir, Path.Combine("content", "fonts"));
        }
        BuiltinMods.ApplyEnabled(s);

        foreach (var dir in BuiltinMods.VersionDirs(s))
        {
            var sounds = Path.Combine(dir, "content", "sounds");
            if (s.OldUiSounds && Directory.Exists(s.SoundsFolderPath))
                foreach (var file in Directory.GetFiles(s.SoundsFolderPath))
                    Replace(dir, Path.Combine(sounds, Path.GetFileName(file)), file);

            if (s.OldOofSound && File.Exists(s.DeathSoundPath))
                foreach (var name in new[] { "oof.ogg", "ouch.ogg" })
                    Replace(dir, Path.Combine(sounds, name), s.DeathSoundPath);

            if (File.Exists(s.CustomFontPath)) ApplyFont(dir, s.CustomFontPath);
        }
    }

    public static void RestoreAll(LauncherSettings s)
    {
        foreach (var dir in BuiltinMods.VersionDirs(s))
        {
            Restore(dir, Path.Combine("content", "sounds"));
            Restore(dir, Path.Combine("content", "fonts"));
        }
    }

    // Меняем только существующие файлы Roblox и один раз сохраняем оригинал
    private static void Replace(string versionDir, string target, string source)
    {
        if (!File.Exists(target)) return;
        Backup(versionDir, target);
        File.Copy(source, target, true);
    }

    private static void Backup(string versionDir, string target)
    {
        var backup = Path.Combine(BackupRoot, Path.GetFileName(versionDir), Path.GetRelativePath(versionDir, target));
        if (File.Exists(backup)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
        File.Copy(target, backup);
    }

    private static void Restore(string versionDir, string subfolder)
    {
        var root = Path.Combine(BackupRoot, Path.GetFileName(versionDir));
        var from = Path.Combine(root, subfolder);
        if (!Directory.Exists(from)) return;
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(versionDir, Path.GetRelativePath(root, file)), true);
    }

    private static void ApplyFont(string versionDir, string source)
    {
        var fonts = Path.Combine(versionDir, "content", "fonts");
        var families = Path.Combine(fonts, "families");
        if (!Directory.Exists(families)) return;
        var name = "BetterBloxFont" + Path.GetExtension(source).ToLowerInvariant();
        File.Copy(source, Path.Combine(fonts, name), true);

        foreach (var json in Directory.GetFiles(families, "*.json"))
        {
            // значки и эмодзи не трогаем, иначе пропадут кнопки и смайлы
            var file = Path.GetFileName(json);
            if (file.Contains("Icon", StringComparison.OrdinalIgnoreCase) ||
                file.Contains("Emoji", StringComparison.OrdinalIgnoreCase)) continue;

            var root = JsonNode.Parse(File.ReadAllText(json));
            if (root?["faces"] is not JsonArray faces) continue;
            foreach (var face in faces.OfType<JsonObject>())
                face["assetId"] = "rbxasset://fonts/" + name;
            Backup(versionDir, json);
            File.WriteAllText(json, root.ToJsonString());
        }
    }
}
