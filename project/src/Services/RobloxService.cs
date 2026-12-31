using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using BetterBlox.Models;

namespace BetterBlox.Services;

public record RobloxInstallInfo(
    bool IsInstalled,
    string? ExecutablePath,
    string? VersionFolder,
    string? VersionName,
    int FileCount,
    double SizeMb,
    DateTime? LastUpdated);

public record DiskSpaceInfo(
    string DriveName,
    double FreeGb,
    double TotalGb,
    double RobloxSizeMb,
    double CacheSizeMb);

public static class RobloxService
{
    public static string OfficialVersionsRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Roblox",
        "Versions");

    public static string OfficialRobloxRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Roblox");

    public static string GlobalBasicSettingsPath => Path.Combine(OfficialRobloxRoot, "GlobalBasicSettings_13.xml");

    private const string OfficialRobloxDownloadUrl = "https://www.roblox.com/download/client?os=win";

    public static async Task<(bool Success, string Message)> DownloadAndInstallOfficialRobloxAsync(
        IProgress<(double Percent, string Status)>? progress = null,
        CancellationToken ct = default)
    {
        try
        {
            string cacheDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BetterBlox",
                "Cache");
            Directory.CreateDirectory(cacheDir);
            string installerPath = Path.Combine(cacheDir, "RobloxPlayerInstaller.exe");

            progress?.Report((5, "Connecting to Roblox…"));

            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("BetterBlox/2.5.0");

            using var response = await http.GetAsync(OfficialRobloxDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            long? totalBytes = response.Content.Headers.ContentLength;
            await using var src = await response.Content.ReadAsStreamAsync(ct);
            await using var dst = new FileStream(installerPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

            byte[] buffer = new byte[81920];
            long readTotal = 0;
            int read;
            while ((read = await src.ReadAsync(buffer, ct)) > 0)
            {
                await dst.WriteAsync(buffer.AsMemory(0, read), ct);
                readTotal += read;
                if (totalBytes.HasValue && totalBytes.Value > 0)
                {
                    double pct = 5.0 + (readTotal / (double)totalBytes.Value) * 65.0;
                    progress?.Report((Math.Clamp(pct, 5, 70), $"Downloading Roblox… {pct:0}%"));
                }
                else
                {
                    double mb = readTotal / (1024.0 * 1024.0);
                    progress?.Report((40, $"Downloading Roblox… {mb:0.0} MB"));
                }
            }

            await dst.FlushAsync(ct);
            dst.Close();

            progress?.Report((75, "Installing Roblox…"));

            var proc = Process.Start(new ProcessStartInfo(installerPath)
            {
                UseShellExecute = true,
                WorkingDirectory = cacheDir
            });

            if (proc is not null)
            {
                await Task.Run(() => proc.WaitForExit(180_000), ct);
            }

            progress?.Report((92, "Looking for Roblox Player…"));

            // Brief retry loop while Roblox finishes writing its version directory
            for (int i = 0; i < 10; i++)
            {
                if (FindOfficialExecutable("RobloxPlayerBeta.exe") is not null)
                {
                    progress?.Report((100, "Roblox installed"));
                    return (true, "BetterBlox installed Roblox successfully.");
                }
                await Task.Delay(1000, ct);
            }

            return (false, "Setup finished but RobloxPlayerBeta.exe was not found.");
        }
        catch (Exception ex)
        {
            return (false, $"Roblox installation failed. {ex.Message}");
        }
    }

    public static List<string> FindAllOfficialPlayerExecutables(string? customOverride = null)
    {
        var results = new List<string>();

        if (!string.IsNullOrWhiteSpace(customOverride) && File.Exists(customOverride))
        {
            string fileName = Path.GetFileName(customOverride);
            if (fileName.Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase) &&
                !IsThirdPartyBootstrapperPath(customOverride))
            {
                results.Add(customOverride);
            }
        }

        string[] roots =
        {
            OfficialVersionsRoot,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox", "Versions"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Roblox", "Versions")
        };

        foreach (string root in roots)
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                foreach (string dir in Directory.GetDirectories(root))
                {
                    string exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                    if (File.Exists(exe) && !results.Contains(exe, StringComparer.OrdinalIgnoreCase))
                        results.Add(exe);
                }
            }
            catch { }
        }

        return results.OrderByDescending(File.GetLastWriteTimeUtc).ToList();
    }

    private static bool IsThirdPartyBootstrapperPath(string path) =>
        path.Contains("Froststrap", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("Bloxstrap", StringComparison.OrdinalIgnoreCase) ||
        path.Contains("Fishstrap", StringComparison.OrdinalIgnoreCase);

    public static string? FindOfficialExecutable(string executableName, string? customOverride = null)
    {
        if (executableName.Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase))
            return FindAllOfficialPlayerExecutables(customOverride).FirstOrDefault();

        string[] roots =
        {
            OfficialVersionsRoot,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Roblox", "Versions"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Roblox", "Versions")
        };

        foreach (string root in roots)
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                string? found = Directory.GetDirectories(root)
                    .Select(dir => Path.Combine(dir, executableName))
                    .Where(File.Exists)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
                if (found is not null) return found;
            }
            catch { }
        }

        return null;
    }

    public static bool IsRobloxRunning()
    {
        try
        {
            return Process.GetProcessesByName("RobloxPlayerBeta").Length > 0;
        }
        catch { return false; }
    }

    public static int KillRunningRoblox()
    {
        int killed = 0;
        try
        {
            foreach (var proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    proc.Kill(entireProcessTree: true);
                    killed++;
                }
                catch { }
            }
        }
        catch { }
        return killed;
    }

    public static RobloxInstallInfo InspectInstall(string executableName, string? customOverride = null)
    {
        string? exe = FindOfficialExecutable(executableName, customOverride);
        if (exe is null)
            return new RobloxInstallInfo(false, null, null, null, 0, 0, null);

        string? versionDir = Path.GetDirectoryName(exe);
        string versionName = versionDir is not null ? Path.GetFileName(versionDir) : "unknown";
        int fileCount = 0;
        long totalBytes = 0;
        DateTime? lastUpdated = null;

        if (versionDir is not null && Directory.Exists(versionDir))
        {
            try
            {
                lastUpdated = File.GetLastWriteTime(exe);
                foreach (string file in Directory.EnumerateFiles(versionDir, "*", SearchOption.AllDirectories))
                {
                    fileCount++;
                    try { totalBytes += new FileInfo(file).Length; } catch { }
                }
            }
            catch { }
        }

        return new RobloxInstallInfo(true, exe, versionDir, versionName, fileCount,
            Math.Round(totalBytes / (1024.0 * 1024.0), 1), lastUpdated);
    }

    public static DiskSpaceInfo InspectDiskSpace()
    {
        string root = Path.GetPathRoot(OfficialRobloxRoot) ?? "C:\\";
        double freeGb = 0;
        double totalGb = 0;
        try
        {
            var drive = new DriveInfo(root);
            freeGb = Math.Round(drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0), 1);
            totalGb = Math.Round(drive.TotalSize / (1024.0 * 1024.0 * 1024.0), 1);
        }
        catch { }

        double robloxMb = GetDirectorySizeMb(OfficialVersionsRoot);
        double cacheMb = GetDirectorySizeMb(Path.Combine(OfficialRobloxRoot, "logs"))
                       + GetDirectorySizeMb(Path.Combine(OfficialRobloxRoot, "Downloads"))
                       + GetDirectorySizeMb(Path.Combine(OfficialRobloxRoot, "http"));

        return new DiskSpaceInfo(root, freeGb, totalGb, Math.Round(robloxMb, 1), Math.Round(cacheMb, 1));
    }

    private static double GetDirectorySizeMb(string path)
    {
        if (!Directory.Exists(path)) return 0;
        long bytes = 0;
        try
        {
            foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try { bytes += new FileInfo(file).Length; } catch { }
            }
        }
        catch { }
        return bytes / (1024.0 * 1024.0);
    }

    public static int CleanCacheAndLogs()
    {
        int removedFiles = 0;
        string[] targets =
        {
            Path.Combine(OfficialRobloxRoot, "logs"),
            Path.Combine(OfficialRobloxRoot, "Downloads"),
            Path.Combine(OfficialRobloxRoot, "http")
        };

        foreach (string folder in targets)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                try
                {
                    File.Delete(file);
                    removedFiles++;
                }
                catch { }
            }
        }

        return removedFiles;
    }

    public static string? GetClientSettingsPath(LauncherSettings settings)
    {
        string? exe = FindOfficialExecutable("RobloxPlayerBeta.exe", settings.CustomRobloxPath);
        if (exe is null) return null;
        return Path.Combine(Path.GetDirectoryName(exe)!, "ClientSettings", "ClientAppSettings.json");
    }

    public static JsonObject BuildFastFlagsObject(LauncherSettings settings)
    {
        var flags = new JsonObject();

        // FPS Limit
        flags["DFIntTaskSchedulerTargetFps"] = settings.FpsLimit > 0 ? settings.FpsLimit : 9999;
        flags["FFlagDebugDisplayFPS"] = settings.ShowFpsCounter;

        // Rendering Mode
        switch (settings.RenderingMode)
        {
            case "Direct3D 11":
                flags["FFlagDebugGraphicsPreferD3D11"] = true;
                flags["FFlagDebugGraphicsDisableDirect3D11"] = false;
                break;
            case "Direct3D 10":
                flags["FFlagDebugGraphicsPreferD3D11FL10"] = true;
                break;
            case "Vulkan":
                flags["FFlagDebugGraphicsPreferVulkan"] = true;
                break;
            case "OpenGL":
                flags["FFlagDebugGraphicsPreferOpenGL"] = true;
                break;
        }

        // MSAA
        switch (settings.MsaaSamples)
        {
            case "Off (0)": flags["FIntDebugForceMSAASamples"] = 0; break;
            case "1x": flags["FIntDebugForceMSAASamples"] = 1; break;
            case "2x": flags["FIntDebugForceMSAASamples"] = 2; break;
            case "4x": flags["FIntDebugForceMSAASamples"] = 4; break;
        }

        // Lighting Technology
        switch (settings.LightingTechnology)
        {
            case "Voxel": flags["DFFlagDebugRenderForceTechnologyVoxel"] = true; break;
            case "ShadowMap": flags["FFlagDebugForceFutureIsBrightPhase2"] = true; break;
            case "Future": flags["FFlagDebugForceFutureIsBrightPhase3"] = true; break;
        }

        if (settings.DisableShadows)
            flags["FIntRenderShadowIntensity"] = 0;

        if (settings.DisablePostFx)
            flags["FFlagDisablePostFx"] = true;

        if (settings.DisableGrass)
        {
            flags["FIntFRMMinGrassDistance"] = 0;
            flags["FIntFRMMaxGrassDistance"] = 0;
        }

        if (settings.OldEscMenu)
            flags["FFlagDisableNewIGMinDUA"] = true;

        if (settings.DisableTelemetry)
        {
            flags["FFlagDebugDisableTelemetryEphemeralCounter"] = true;
            flags["FFlagDebugDisableTelemetryEphemeralStat"] = true;
            flags["FFlagDebugDisableTelemetryEventIngest"] = true;
            flags["FFlagDebugDisableTelemetryPoint"] = true;
            flags["FFlagDebugDisableTelemetryV2Counter"] = true;
            flags["FFlagDebugDisableTelemetryV2Event"] = true;
            flags["FFlagDebugDisableTelemetryV2Stat"] = true;
        }

        if (settings.DisableCrashHandler)
            flags["FFlagEnableCrashReporter"] = false;

        if (settings.OptimizeNetworkMtu && settings.NetworkMtuSize >= 576 && settings.NetworkMtuSize <= 1500)
            flags["DFIntConnectionMTUSize"] = settings.NetworkMtuSize;

        if (settings.LowDetailDistance > 0)
            flags["DFIntCSGLevelOfDetailSwitchingDistance"] = settings.LowDetailDistance;

        // Custom FastFlags override presets
        foreach (var entry in settings.CustomFastFlags)
        {
            if (string.IsNullOrWhiteSpace(entry.Name)) continue;
            string name = entry.Name.Trim();
            string raw = (entry.Value ?? string.Empty).Trim();

            if (entry.Type == "Bool" || bool.TryParse(raw, out _))
            {
                if (bool.TryParse(raw, out bool b)) flags[name] = b;
                else flags[name] = raw.Equals("1") || raw.Equals("yes", StringComparison.OrdinalIgnoreCase);
            }
            else if (entry.Type == "Int" || int.TryParse(raw, out _))
            {
                if (int.TryParse(raw, out int iv)) flags[name] = iv;
                else flags[name] = raw;
            }
            else
            {
                flags[name] = raw;
            }
        }

        return flags;
    }

    /// <summary>
    /// Writes BOTH Roblox's GlobalBasicSettings_13.xml (real FPS cap & Graphics Quality!)
    /// AND ClientAppSettings.json across EVERY official RobloxPlayerBeta version folder
    /// plus %LocalAppData%\Roblox\ClientSettings\ClientAppSettings.json.
    /// </summary>
    public static (bool Success, string Message, int FlagCount) ApplySettingsToOfficialRoblox(LauncherSettings settings)
    {
        JsonObject flags = BuildFastFlagsObject(settings);
        string json = flags.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        int writtenJsonFiles = 0;
        bool updatedXml = false;

        try
        {
            // 1. Write ClientAppSettings.json to EVERY detected official RobloxPlayerBeta version folder
            var allExes = FindAllOfficialPlayerExecutables(settings.CustomRobloxPath);
            var targetFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string exe in allExes)
            {
                string? dir = Path.GetDirectoryName(exe);
                if (dir is not null)
                    targetFolders.Add(Path.Combine(dir, "ClientSettings"));
            }

            // Also write to shared %LocalAppData%\Roblox\ClientSettings
            if (Directory.Exists(OfficialRobloxRoot))
                targetFolders.Add(Path.Combine(OfficialRobloxRoot, "ClientSettings"));

            foreach (string folder in targetFolders)
            {
                try
                {
                    Directory.CreateDirectory(folder);
                    string cfgPath = Path.Combine(folder, "ClientAppSettings.json");
                    if (settings.BackupClientSettings && File.Exists(cfgPath))
                        File.Copy(cfgPath, Path.Combine(folder, "ClientAppSettings.backup.json"), overwrite: true);

                    File.WriteAllText(cfgPath, json);
                    writtenJsonFiles++;
                }
                catch { }
            }

            // 2. Patch REAL Roblox GlobalBasicSettings_13.xml (FramerateCap & GraphicsQualityLevel)
            updatedXml = UpdateGlobalBasicSettingsXml(settings);

            if (writtenJsonFiles == 0 && !updatedXml)
                return (false, "Roblox Player is not installed.", 0);

            string xmlStatus = updatedXml ? " + GlobalBasicSettings_13.xml" : "";
            string restartHint = IsRobloxRunning() ? " (restart Roblox)" : "";
            return (true, $"Saved {flags.Count} flags to {writtenJsonFiles} files{xmlStatus}{restartHint}.", flags.Count);
        }
        catch (Exception ex)
        {
            return (false, $"Could not apply Roblox settings. {ex.Message}", 0);
        }
    }

    private static bool UpdateGlobalBasicSettingsXml(LauncherSettings settings)
    {
        if (!File.Exists(GlobalBasicSettingsPath)) return false;

        try
        {
            if (settings.BackupClientSettings)
            {
                string backupXml = Path.Combine(OfficialRobloxRoot, "GlobalBasicSettings_13.backup.xml");
                if (!File.Exists(backupXml))
                    File.Copy(GlobalBasicSettingsPath, backupXml, overwrite: true);
            }

            var doc = XDocument.Load(GlobalBasicSettingsPath);
            var props = doc.Descendants("Properties").FirstOrDefault();
            if (props is null) return false;

            // Real FramerateCap in Roblox!
            int targetFps = settings.FpsLimit > 0 ? Math.Clamp(settings.FpsLimit, 24, 9999) : 9999;
            SetXmlInt(props, "FramerateCap", targetFps);

            // Real Graphics Quality Level (1..10) if user explicitly chose one (not 0=Auto)
            if (settings.GraphicsQualityLevel >= 1 && settings.GraphicsQualityLevel <= 10)
            {
                SetXmlToken(props, "SavedQualityLevel", settings.GraphicsQualityLevel);
                SetXmlInt(props, "GraphicsQualityLevel", settings.GraphicsQualityLevel);
            }

            doc.Save(GlobalBasicSettingsPath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void SetXmlInt(XElement props, string name, int value)
    {
        var el = props.Elements("int").FirstOrDefault(e => (string?)e.Attribute("name") == name);
        if (el is not null)
            el.Value = value.ToString();
        else
            props.Add(new XElement("int", new XAttribute("name", name), value.ToString()));
    }

    private static void SetXmlToken(XElement props, string name, int value)
    {
        var el = props.Elements("token").FirstOrDefault(e => (string?)e.Attribute("name") == name);
        if (el is not null)
            el.Value = value.ToString();
        else
            props.Add(new XElement("token", new XAttribute("name", name), value.ToString()));
    }

    public static (bool Success, string Message) LaunchOfficialRoblox(
        string executableName,
        string productName,
        LauncherSettings settings,
        bool applyFlagsFirst = true, bool withoutMods = false)
    {
        string? exePath = FindOfficialExecutable(executableName, settings.CustomRobloxPath);
        if (exePath is null)
            return (false, $"{productName} not found. Install Roblox from roblox.com.");

        if (IsThirdPartyBootstrapperPath(exePath))
            return (false, "Third-party launcher detected. Choose the official Roblox client.");

        if (executableName.Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase))
        {
            string dir = Path.GetDirectoryName(exePath)!;
            try
            {
                if (withoutMods)
                {
                    if (IsRobloxRunning()) return (false, "Close Roblox before playing without mods.");
                    ModLaunch.Suspend(dir);
                }
                else
                {
                    if (ModLaunch.IsSuspended(dir) && IsRobloxRunning())
                        return (false, "Close Roblox before switching back to your mods.");
                    ModLaunch.Resume(dir);
                    if (applyFlagsFirst) ApplySettingsToOfficialRoblox(settings);
                    BuiltinMods.RestoreRetiredMods(settings);
                    try { UserMods.Apply(settings); }
                    catch (Exception) { BuiltinMods.ApplyEnabled(settings); }
                }
            }
            catch (Exception ex)
            {
                return (false, "Could not switch mods. Close Roblox and try again. " + ex.Message);
            }
        }

        try
        {
            string arguments = "";
            if (executableName.Equals("RobloxPlayerBeta.exe", StringComparison.OrdinalIgnoreCase))
                arguments = settings.GameLanguage switch
                {
                    "English" => "-app --rloc en_us --gloc en_us",
                    "Russian" => "-app --rloc ru_ru --gloc ru_ru",
                    _ => ""
                };
            Process.Start(new ProcessStartInfo(exePath)
            {
                UseShellExecute = true,
                Arguments = arguments,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? string.Empty
            });
            return (true, $"Launched {productName}.");
        }
        catch (Exception ex)
        {
            if (withoutMods)
            {
                try { ModLaunch.Resume(Path.GetDirectoryName(exePath)!); }
                catch (Exception restoreError)
                {
                    return (false, "Launch failed. Use Play to restore your mods. " + restoreError.Message);
                }
            }
            return (false, $"Could not start {productName}. {ex.Message}");
        }
    }
}
