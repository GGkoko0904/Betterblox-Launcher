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
    public long ProfileId { get; set; }
    public int Typeface { get; set; }
    public int Corners { get; set; } = 16;
    public int Tint { get; set; } = 55;
    public bool LiquidGlass { get; set; } = true;
    public int PanelAlpha { get; set; } = 94;
    public int Speed { get; set; } = 100;
    public bool FeedbackConfigured { get; set; }
    public int ClickSound { get; set; }
    public int ClickVolume { get; set; } = 38;
    public int ClickEffect { get; set; }
    public int AvatarScale { get; set; } = 100;
    public int Stars { get; set; } = 110;
    public string PlayLabel { get; set; } = "Play";
    public List<string> Favorites { get; set; } = new();

    // Profile / UI
    public bool SetupDone {get;set;}
    public string GameLanguage { get; set; } = "Default";
    public string Language { get; set; } = "English";
    public string Theme { get; set; } = "Blue and white"; // Сине-белая, Тёмная, Глубокий океан, Ледяной неон
    public string BootstrapperStyle { get; set; } = "BetterBlox (Blue and white)";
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
    public string DiscordCustomStatus { get; set; } = "Playing via BetterBlox";
    public bool GameHistoryEnabled { get; set; } = true;
    public bool AllowMultiInstance { get; set; } = false;
    public bool LaunchNotifications { get; set; } = true;

    // Engine & Graphics (Froststrap 1-to-1 + GlobalBasicSettings_13.xml)
    public int FpsLimit { get; set; } = 144; // 0 = Unlimited
    public int GraphicsQualityLevel { get; set; } = 0; // 0 = Авто/не менять, 1..10
    public bool ShowFpsCounter { get; set; } = true;
    public string RenderingMode { get; set; } = "Default";
    public string MsaaSamples { get; set; } = "Default";
    public string LightingTechnology { get; set; } = "Default";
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
    public string CursorSet { get; set; } = "Windows";
    public string CustomCursorPath { get; set; } = string.Empty;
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
                    // Earlier releases automatically saved enabled feedback on first run.
                    if (!loaded.FeedbackConfigured)
                        loaded.ClickSound = loaded.ClickEffect = 0;
                    loaded.CustomFastFlags ??= new List<FastFlagEntry>();
                    return loaded;
                }
            }
        }
        catch { }

        return new LauncherSettings();
    }

    // Migrate built-in labels from 2.4 and earlier. Leave custom text and file paths alone.
    public void NormalizeLabels()
    {
        static string ConvertLabel(string? value) => value switch
        {
            "По умолчанию" => "Default",
            "Играть" => "Play",
            "Сине-белая" => "Blue and white",
            "Тёмная" => "Midnight",
            "Глубокий океан" => "Deep ocean",
            "Ледяной неон" => "Glacier",
            "Аметист" => "Amethyst",
            "Сакура" => "Cherry blossom",
            "Закат" => "Sunset",
            "Изумруд" => "Emerald",
            "Рубин" => "Ruby",
            "Янтарь" => "Amber",
            "Лаванда" => "Lavender",
            "Лайм" => "Lime",
            "Сине-белый (BetterBlox)" => "Blue and white (BetterBlox)",
            "Старый (2006)" => "Classic (2006)",
            "Старый (2013)" => "Classic (2013)",
            "Точка (Crosshair)" => "Dot (Crosshair)",
            "Пользовательский" => "Custom",
            "Русский" => "Russian",
            "Выкл (0)" => "Off (0)",
            "BetterBlox (Сине-белый)" => "BetterBlox (Blue and white)",
            "Играет через BetterBlox" => "Playing via BetterBlox",
            _ => value ?? string.Empty
        };
        Language = "English";
        Theme = ConvertLabel(Theme);
        GameLanguage = ConvertLabel(GameLanguage);
        CursorSet = ConvertLabel(CursorSet);
        if (CursorSet == "Default") CursorSet = "Windows";
        RenderingMode = ConvertLabel(RenderingMode);
        MsaaSamples = ConvertLabel(MsaaSamples);
        LightingTechnology = ConvertLabel(LightingTechnology);
        if (PlayLabel == "Играть") PlayLabel = "Play";
        if (DiscordCustomStatus == "Играет через BetterBlox") DiscordCustomStatus = "Playing via BetterBlox";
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
            case "Maximum FPS":
                FpsLimit = 0;
                GraphicsQualityLevel = 1;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "Off (0)";
                LightingTechnology = "Voxel";
                DisableShadows = true;
                DisablePostFx = true;
                DisableGrass = true;
                DisableTelemetry = true;
                OptimizeNetworkMtu = true;
                break;

            case "Power saving":
                FpsLimit = 60;
                GraphicsQualityLevel = 3;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "Off (0)";
                LightingTechnology = "Voxel";
                DisableShadows = true;
                DisablePostFx = true;
                DisableGrass = true;
                DisableTelemetry = true;
                OptimizeNetworkMtu = false;
                break;

            case "Balanced":
                FpsLimit = 144;
                GraphicsQualityLevel = 5;
                ShowFpsCounter = true;
                RenderingMode = "Direct3D 11";
                MsaaSamples = "1x";
                LightingTechnology = "ShadowMap";
                DisableShadows = false;
                DisablePostFx = true;
                DisableGrass = false;
                DisableTelemetry = true;
                OptimizeNetworkMtu = false;
                break;

            case "Ultra":
                FpsLimit = 240;
                GraphicsQualityLevel = 10;
                ShowFpsCounter = true;
                RenderingMode = "Vulkan";
                MsaaSamples = "4x";
                LightingTechnology = "Future";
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
                RenderingMode = "Default";
                MsaaSamples = "Default";
                LightingTechnology = "Default";
                DisableShadows = false;
                DisablePostFx = false;
                DisableGrass = false;
                DisableTelemetry = false;
                OptimizeNetworkMtu = false;
                break;
        }
    }
}
