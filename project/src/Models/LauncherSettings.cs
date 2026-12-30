using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BetterBlox.Models;

public class FastFlagEntry
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = "true";
    public string Type { get; set; } = "Bool"; // Bool, Int, String
}

public class LauncherSettings
{
    public string Accent { get; set; } = "";
    public string Wallpaper { get; set; } = "";
    public int Scene { get; set; }
    public int Typeface { get; set; }
    public int Corners { get; set; } = 16;
    public int Tint { get; set; } = 55;
    public int PanelAlpha { get; set; } = 94;
    public int Speed { get; set; } = 100;
    public int PlanetScale { get; set; } = 90;
    public int Stars { get; set; } = 110;
    public string PlayLabel { get; set; } = "Играть";
    public List<string> Favorites { get; set; } = new();

    // Profile / UI
    public string DisplayName { get; set; } = Environment.UserName;
    public bool SetupDone {get;set;}
    public string GameLanguage { get; set; } = "По умолчанию";
    public string Language { get; set; } = "English";
    public string Theme { get; set; } = "Сине-белая"; // Сине-белая, Тёмная, Глубокий океан, Ледяной неон
    public string BootstrapperStyle { get; set; } = "BetterBlox (Сине-белый)";
    public bool EnableParticles { get; set; } = true;
    public bool ShowLogoInHeader { get; set; } = true;
    public string CustomIconPath { get; set; } = string.Empty;
    public bool EnableTrayIcon { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;

    // Integrations (Froststrap 1-to-1)
    public bool ActivityTracking { get; set; } = true;
    public bool QueryServerLocation { get; set; } = true;
    public bool DiscordRpcEnabled { get; set; } = false;
    public bool DiscordDisplayGameName { get; set; } = true;
    public bool DiscordAllowJoining { get; set; } = false;
    public bool DiscordShowAccount { get; set; } = true;
    public bool DiscordHideWhenIdle { get; set; } = false;
    public string DiscordCustomStatus { get; set; } = "Играет через BetterBlox";
    public bool GameHistoryEnabled { get; set; } = true;
    public bool AllowMultiInstance { get; set; } = false;
    public bool LaunchNotifications { get; set; } = true;

    // Engine & Graphics (Froststrap 1-to-1 + GlobalBasicSettings_13.xml)
    public int FpsLimit { get; set; } = 144; // 0 = Unlimited
    public int GraphicsQualityLevel { get; set; } = 0; // 0 = Авто/не менять, 1..10
    public bool ShowFpsCounter { get; set; } = true;
    public string RenderingMode { get; set; } = "По умолчанию";
    public string MsaaSamples { get; set; } = "По умолчанию";
    public string LightingTechnology { get; set; } = "По умолчанию";
    public string TextureQuality { get; set; } = "По умолчанию";
    public bool DisableShadows { get; set; } = false;
    public bool DisablePostFx { get; set; } = false;
    public bool DisableGrass { get; set; } = false;
    public bool DisableTelemetry { get; set; } = true;
    public bool DisableCrashHandler { get; set; } = false;
    public bool OldEscMenu { get; set; } = false;
    public bool OptimizeNetworkMtu { get; set; } = false;
    public int NetworkMtuSize { get; set; } = 1392;
    public int LowDetailDistance { get; set; } = 0;

    // Modding (Froststrap 1-to-1)
    public string CursorSet { get; set; } = "По умолчанию";
    public string CustomCursorPath { get; set; } = string.Empty;
    public int CursorSize { get; set; } = 64; // 24..128 px
    public bool OldOofSound { get; set; } = false;
    public bool OldUiSounds { get; set; } = false;
    public string CustomFontPath { get; set; } = string.Empty;
    public bool DarkCursorEnabled { get; set; } = false;
    public string DeathSoundPath { get; set; } = string.Empty;
    public string SoundsFolderPath { get; set; } = string.Empty;

    // Deployment (Strictly Official Roblox)
    public string CustomRobloxPath { get; set; } = string.Empty;
    public bool AutoApplyFlagsOnLaunch { get; set; } = true;
    public bool ShowSplashScreen { get; set; } = true;
    public bool ConfirmLaunch { get; set; } = false;
    public bool CloseAfterLaunch { get; set; } = false;
    public bool MinimizeOnLaunch { get; set; } = false;
    public bool BackupClientSettings { get; set; } = true;
    public bool CleanOldVersionsCache { get; set; } = false;

    public List<string> EnabledBuiltinMods { get; set; } = new();

    // Custom FastFlags
    public List<FastFlagEntry> CustomFastFlags { get; set; } = new();

    public static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BetterBlox",
        "settings.json");

    public static string ModsFolderPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BetterBlox",
        "Mods");

    public static LauncherSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                string json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<LauncherSettings>(json);
                if (loaded is not null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.DisplayName))
                        loaded.DisplayName = Environment.UserName;
                    loaded.CustomFastFlags ??= new List<FastFlagEntry>();
                    return loaded;
                }
            }
        }
        catch { }

        return new LauncherSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(this, options));
    }

    public void ApplyPreset(string presetName)
    {
        switch (presetName)
        {
            case "Максимум FPS":
                FpsLimit = 0;
                GraphicsQualityLevel = 1;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "Выкл (0)";
                LightingTechnology = "Voxel";
                TextureQuality = "0 (Минимум)";
                DisableShadows = true;
                DisablePostFx = true;
                DisableGrass = true;
                DisableTelemetry = true;
                OptimizeNetworkMtu = true;
                break;

            case "Экономия ресурсов":
                FpsLimit = 60;
                GraphicsQualityLevel = 3;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "Выкл (0)";
                LightingTechnology = "Voxel";
                TextureQuality = "1 (Низкое)";
                DisableShadows = true;
                DisablePostFx = true;
                DisableGrass = true;
                DisableTelemetry = true;
                OptimizeNetworkMtu = false;
                break;

            case "Баланс":
                FpsLimit = 144;
                GraphicsQualityLevel = 5;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "1x";
                LightingTechnology = "ShadowMap";
                TextureQuality = "2 (Среднее)";
                DisableShadows = false;
                DisablePostFx = true;
                DisableGrass = false;
                DisableTelemetry = true;
                OptimizeNetworkMtu = false;
                break;

            case "Ультра графика":
                FpsLimit = 240;
                GraphicsQualityLevel = 10;
                ShowFpsCounter = true;
                RenderingMode = "Vulkan";
                MsaaSamples = "4x";
                LightingTechnology = "Future";
                TextureQuality = "3 (Максимум)";
                DisableShadows = false;
                DisablePostFx = false;
                DisableGrass = false;
                DisableTelemetry = true;
                OptimizeNetworkMtu = false;
                break;

            default:
                FpsLimit = 144;
                GraphicsQualityLevel = 0;
                ShowFpsCounter = false;
                RenderingMode = "По умолчанию";
                MsaaSamples = "По умолчанию";
                LightingTechnology = "По умолчанию";
                TextureQuality = "По умолчанию";
                DisableShadows = false;
                DisablePostFx = false;
                DisableGrass = false;
                DisableTelemetry = false;
                OptimizeNetworkMtu = false;
                break;
        }
    }
}
