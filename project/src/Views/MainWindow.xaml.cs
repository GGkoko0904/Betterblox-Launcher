using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BetterBlox.Models;
using BetterBlox.Services;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using MessageBox = System.Windows.MessageBox;
using ComboBox = System.Windows.Controls.ComboBox;

namespace BetterBlox;

public partial class MainWindow : Window
{
    private LauncherSettings _settings;
    private readonly ObservableCollection<FastFlagEntry> _fastFlags = new();
    private RobloxInstallInfo _playerInfo = new(false, null, null, null, 0, 0, null);
    private RobloxInstallInfo _studioInfo = new(false, null, null, null, 0, 0, null);
    private Forms.NotifyIcon? _trayIcon;
    private bool _reallyExit;
    private bool _isInstallingRoblox;
    private bool _loadingUi = true;
    private readonly DispatcherTimer _settingsSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };

    public MainWindow()
    {
        InitializeComponent();
        InitStudio();
        _settingsSaveTimer.Tick += (_, _) =>
        {
            _settingsSaveTimer.Stop();
            try { _settings.Save(); SettingsSavedHint.Text = "Сохранено"; }
            catch { SettingsSavedHint.Text = "Ошибка сохранения"; }
        };
        _settings = LauncherSettings.Load();
        ListFastFlags.ItemsSource = _fastFlags;

        using (var preferences = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\BetterBlox", true))
        {
            if (preferences?.GetValue("SetupLanguage") is string language && language is "English" or "Russian")
            {
                _settings.Language = language == "Russian" ? "Русский" : "English";
                _settings.SetupDone = true;
                _settings.Save();
                preferences.DeleteValue("SetupLanguage", false);
            }
        }
        if (!_settings.SetupDone && !SetupOptions()) { System.Windows.Application.Current.Shutdown(); return; }
        LoadSettingsIntoUi();
        SetupCustomTrayIcon();
        ApplyCustomIconVisuals();
        ApplyThemeVisuals();
        RefreshRobloxInfo();

        Loaded += (_,_) => TranslateUi();
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;
    }

    // ================================================================
    // CUSTOM ROBLOX SYSTEM TRAY
    // ================================================================
    private void SetupCustomTrayIcon()
    {
        DisposeTrayIcon();
        if (!_settings.EnableTrayIcon) return;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Открыть BetterBlox", null, (_, _) => Dispatcher.Invoke(RestoreFromTray));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("▶ Запустить Roblox", null, (_, _) => Dispatcher.Invoke(() => Play_Click(this, new RoutedEventArgs())));
        menu.Items.Add("🛠 Запустить Studio", null, (_, _) => Dispatcher.Invoke(() => LaunchStudio_Click(this, new RoutedEventArgs())));
        menu.Items.Add("⚙ Применить настройки", null, (_, _) => Dispatcher.Invoke(() => SaveAndApply_Click(this, new RoutedEventArgs())));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("■ Закрыть Roblox", null, (_, _) =>
        {
            int k = RobloxService.KillRunningRoblox();
            Dispatcher.Invoke(() => ShowToast(k > 0 ? $"Закрыто процессов Roblox: {k}" : "Roblox не запущен."));
        });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) =>
        {
            _reallyExit = true;
            Dispatcher.Invoke(Close);
        });

        _trayIcon = new Forms.NotifyIcon
        {
            Text = "BetterBlox — Официальный Roblox",
            ContextMenuStrip = menu,
            Icon = LoadWindowsIconForTray(),
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void DisposeTrayIcon()
    {
        if (_trayIcon is null) return;
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayIcon = null;
    }

    private Icon LoadWindowsIconForTray()
    {
        try
        {
            string? custom = _settings.CustomIconPath;
            if (!string.IsNullOrWhiteSpace(custom) && File.Exists(custom))
            {
                if (Path.GetExtension(custom).Equals(".ico", StringComparison.OrdinalIgnoreCase))
                    return new Icon(custom);

                using var bmp = new Bitmap(custom);
                using var resized = new Bitmap(bmp, new System.Drawing.Size(32, 32));
                return System.Drawing.Icon.FromHandle(resized.GetHicon());
            }

            string localIco = Path.Combine(AppContext.BaseDirectory, "logo.ico");
            if (File.Exists(localIco))
                return new Icon(localIco);

            var streamInfo = Application.GetResourceStream(new Uri("pack://application:,,,/logo.png"));
            if (streamInfo is not null)
            {
                using var bmp = new Bitmap(streamInfo.Stream);
                using var resized = new Bitmap(bmp, new System.Drawing.Size(32, 32));
                return System.Drawing.Icon.FromHandle(resized.GetHicon());
            }
        }
        catch { }

        return SystemIcons.Application;
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_reallyExit && _settings.EnableTrayIcon && _settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            _trayIcon?.ShowBalloonTip(1800, "BetterBlox", "Лаунчер свёрнут в трей.", Forms.ToolTipIcon.Info);
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _settingsSaveTimer.Stop();
        try { _settings.Save(); } catch { }
        DisposeTrayIcon();
    }

    // ================================================================
    // WINDOW CHROME & NAVIGATION
    // ================================================================
    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1 && e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void NavTab_Changed(object sender, RoutedEventArgs e)
    {
        if (HomePage is null || FilesPage is null || SettingsPage is null) return;

        bool showHome = TabHome.IsChecked == true;
        HomePage.Visibility = showHome ? Visibility.Visible : Visibility.Collapsed;
        FilesPage.Visibility = TabFiles.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = Visibility.Collapsed;

        ParticleScene.Opacity = showHome ? 1.0 : 0.36;

        if (TabFiles.IsChecked == true)
            RefreshRobloxInfo();
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        TabHome.IsChecked = TabFiles.IsChecked = false;
        HomePage.Visibility = Visibility.Collapsed;
        FilesPage.Visibility = Visibility.Collapsed;
        SettingsPage.Visibility = Visibility.Visible;
        ParticleScene.Opacity = 0.32;
        SettingsScroll.ScrollToTop();
        RefreshJsonPreview();
    }

    private void BackToHome_Click(object sender, RoutedEventArgs e)
    {
        TabHome.IsChecked = true;
        SettingsPage.Visibility = Visibility.Collapsed;
        FilesPage.Visibility = Visibility.Collapsed;
        HomePage.Visibility = Visibility.Visible;
        ParticleScene.Opacity = 1.0;
    }

    private void SettingsSubTab_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelEngine is null) return;
        SettingsScroll.ScrollToTop();

        PanelEngine.Visibility = SubTabEngine.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelFastFlags.Visibility = SubTabFastFlags.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelIntegrations.Visibility = SubTabIntegrations.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelModding.Visibility = SubTabModding.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelAppearance.Visibility = SubTabAppearance.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelDeployment.Visibility = SubTabDeployment.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelBehaviour.Visibility = SubTabBehaviour.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (SubTabFastFlags.IsChecked == true)
            RefreshJsonPreview();
        if (SubTabModding.IsChecked == true)
            UpdateCursorPreview();
    }

    // ================================================================
    // ROBLOX SCANNING, APPLYING & LAUNCHING
    // ================================================================
    private void RefreshRobloxInfo()
    {
        _playerInfo = RobloxService.InspectInstall("RobloxPlayerBeta.exe", _settings.CustomRobloxPath);
        _studioInfo = RobloxService.InspectInstall("RobloxStudioBeta.exe");

        HeroBadgeText.Text = _playerInfo.IsInstalled
            ? $"Roblox Official • {_playerInfo.VersionName}"
            : "Roblox Official";
        HeroSubtitle.Text = _playerInfo.IsInstalled
            ? "Готов к запуску напрямую через официальный Roblox."
            : "Нажмите «Играть» — лаунчер сам скачает и установит официальный Roblox.";
        string cursorLabel = _settings.CursorSet == "По умолчанию" && !_settings.DarkCursorEnabled
            ? "" : $" • Курсор: {(_settings.CursorSet == "По умолчанию" ? "Тёмный" : _settings.CursorSet)}";
        HeroStatusBadge.Text = _playerInfo.IsInstalled
            ? $"Файлы проверены • FPS: {(_settings.FpsLimit == 0 ? "∞" : _settings.FpsLimit)}{cursorLabel}"
            : "Автоустановка готова";
        HeroStatusDot.Fill = new SolidColorBrush(_playerInfo.IsInstalled
            ? MediaColor.FromRgb(74, 222, 128) : MediaColor.FromRgb(96, 178, 255));

        if (_playerInfo.IsInstalled)
        {
            FilesVersionText.Text = $"Roblox Player Official • {_playerInfo.VersionName}";
            FilesPathText.Text = _playerInfo.ExecutablePath ?? string.Empty;
            FilesStatsText.Text = $"{_playerInfo.FileCount} файлов • {_playerInfo.SizeMb} МБ";
        }
        else
        {
            FilesVersionText.Text = "Официальный Roblox Player не найден";
            FilesPathText.Text = RobloxService.OfficialVersionsRoot;
            FilesStatsText.Text = "Установите Roblox с официального сайта roblox.com";
        }

        string? cfgPath = RobloxService.GetClientSettingsPath(_settings);
        ClientSettingsInfoText.Text = cfgPath is not null
            ? $"ClientAppSettings.json: {cfgPath}\nGlobalBasicSettings_13.xml: {RobloxService.GlobalBasicSettingsPath}"
            : "Появится автоматически после установки официального Roblox Player.";

        LblDetectedPlayerPath.Text = _playerInfo.IsInstalled ? $"Player: {_playerInfo.ExecutablePath}" : "Player: не найден";
        LblDetectedStudioPath.Text = _studioInfo.IsInstalled ? $"Studio: {_studioInfo.ExecutablePath}" : "Studio: не найден";
    }

    private void RefreshRoblox_Click(object sender, RoutedEventArgs e)
    {
        RefreshRobloxInfo();
        ShowToast("Список официальных установок Roblox обновлён.");
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        if (_isInstallingRoblox) return;
        SaveSettingsFromUi();

        // Automatically download & install official Roblox if missing!
        if (RobloxService.FindOfficialExecutable("RobloxPlayerBeta.exe", _settings.CustomRobloxPath) is null)
        {
            await RunAutoInstallAsync(launchAfter: true);
            return;
        }

        if (_settings.ConfirmLaunch &&
            MessageBox.Show("Запустить официальный Roblox Player?", "BetterBlox",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        SplashWindow? splash = null;
        if (_settings.ShowSplashScreen)
        {
            splash = new SplashWindow(_settings.Theme, _settings.CustomIconPath);
            splash.Show();
            splash.UpdateProgress(18, "Подготовка официального Roblox...", "Загрузка конфигурации и FastFlags");
            await System.Threading.Tasks.Task.Delay(250);
        }

        if (_settings.AutoApplyFlagsOnLaunch)
        {
            splash?.UpdateProgress(42, "Применение настроек...", "Обновление GlobalBasicSettings_13.xml и ClientAppSettings.json");
            RobloxService.ApplySettingsToOfficialRoblox(_settings);
            await System.Threading.Tasks.Task.Delay(200);

            splash?.UpdateProgress(68, "Установка курсора...", $"Размер: {_settings.CursorSize} px • {_settings.CursorSet}");
            ModService.ApplyCursorPreset(_settings);
            await System.Threading.Tasks.Task.Delay(220);
        }

        splash?.UpdateProgress(88, "Запуск Roblox Player...", "Ожидание окна игры...");
        var result = RobloxService.LaunchOfficialRoblox(
            "RobloxPlayerBeta.exe", "Roblox Player", _settings, applyFlagsFirst: false);

        if (!result.Success)
        {
            splash?.Close();
            MessageBox.Show(result.Message, "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Warning);
            ShowToast(result.Message);
            return;
        }

        if (splash is not null)
        {
            splash.UpdateProgress(100, "Roblox запущен!", "Приятной игры");
            await System.Threading.Tasks.Task.Delay(1100);
            splash.Close();
        }

        ShowToast(result.Message);

        if (_settings.CloseAfterLaunch)
        {
            _reallyExit = true;
            Close();
        }
        else if (_settings.MinimizeOnLaunch)
        {
            WindowState = WindowState.Minimized;
        }
    }

    private async void AutoInstallRoblox_Click(object sender, RoutedEventArgs e)
    {
        if (_isInstallingRoblox) return;
        BackToHome_Click(sender, e);
        await RunAutoInstallAsync(launchAfter: false);
    }

    private async System.Threading.Tasks.Task RunAutoInstallAsync(bool launchAfter)
    {
        _isInstallingRoblox = true;
        HeroPlayButton.IsEnabled = false;
        InstallProgressPanel.Visibility = Visibility.Visible;
        InstallProgressBar.Value = 0;

        var progress = new Progress<(double Percent, string Status)>(p =>
        {
            InstallProgressBar.Value = p.Percent;
            InstallProgressText.Text = p.Status;
        });

        var (ok, msg) = await RobloxService.DownloadAndInstallOfficialRobloxAsync(progress);

        _isInstallingRoblox = false;
        HeroPlayButton.IsEnabled = true;
        InstallProgressPanel.Visibility = Visibility.Collapsed;
        RefreshRobloxInfo();

        if (!ok)
        {
            ShowToast(msg);
            MessageBox.Show(msg, "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ShowToast(msg);

        if (launchAfter)
        {
            var launch = RobloxService.LaunchOfficialRoblox(
                "RobloxPlayerBeta.exe", "Roblox Player", _settings, _settings.AutoApplyFlagsOnLaunch);
            ShowToast(launch.Message);
        }
    }

    private void LaunchStudio_Click(object sender, RoutedEventArgs e)
    {
        var result = RobloxService.LaunchOfficialRoblox("RobloxStudioBeta.exe", "Roblox Studio", _settings, false);
        if (!result.Success)
            MessageBox.Show(result.Message, "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Warning);
        else
            ShowToast(result.Message);
    }

    // ================================================================
    // FILES PAGE ACTIONS
    // ================================================================
    private void CheckDiskSpace_Click(object sender, RoutedEventArgs e)
    {
        var disk = RobloxService.InspectDiskSpace();
        DiskSpaceText.Text = $"Диск {disk.DriveName}: свободно {disk.FreeGb} ГБ из {disk.TotalGb} ГБ • Roblox: {disk.RobloxSizeMb} МБ • Кэш: {disk.CacheSizeMb} МБ";
    }

    private void OpenClientSettingsFolder_Click(object sender, RoutedEventArgs e)
    {
        string? cfg = RobloxService.GetClientSettingsPath(_settings);
        string? dir = cfg is not null ? Path.GetDirectoryName(cfg) : null;
        if (dir is null)
        {
            MessageBox.Show("Сначала установите официальный Roblox Player.", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        Directory.CreateDirectory(dir);
        Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
    }

    private void CleanCache_Click(object sender, RoutedEventArgs e)
    {
        int removed = RobloxService.CleanCacheAndLogs();
        CacheCleanText.Text = $"Очищено временных файлов: {removed}.";
        CheckDiskSpace_Click(sender, e);
    }

    private void ExportConfig_Click(object sender, RoutedEventArgs e)
    {
        SaveSettingsFromUi();
        var dialog = new SaveFileDialog
        {
            Title = "Экспорт настроек BetterBlox",
            Filter = "JSON файлы (*.json)|*.json",
            FileName = "BetterBlox_Config.json"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                File.WriteAllText(dialog.FileName,
                    JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true }));
                MessageBox.Show("Настройки успешно экспортированы!", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ImportConfig_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Импорт настроек BetterBlox",
            Filter = "JSON файлы (*.json)|*.json"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(dialog.FileName));
                if (loaded is not null)
                {
                    _settings = loaded;
                    _settings.CustomFastFlags ??= new();
                    LoadSettingsIntoUi();
                    _settings.Save();
                    ApplyThemeVisuals();
                    ApplyCustomIconVisuals();
                    SetupCustomTrayIcon();
                    RefreshRobloxInfo();
                    MessageBox.Show("Конфигурация импортирована!", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка импорта: {ex.Message}", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // ================================================================
    // SETTINGS LOAD / SAVE / THEME / CUSTOM ICON
    // ================================================================
    private void LoadSettingsIntoUi()
    {
        _loadingUi = true;

        HeaderUserName.Text = _settings.DisplayName;
        UserInitialText.Text = string.IsNullOrWhiteSpace(_settings.DisplayName)
            ? "U" : _settings.DisplayName[..1].ToUpperInvariant();
        TxtDisplayName.Text = _settings.DisplayName;
        LogoBadge.Visibility = _settings.ShowLogoInHeader ? Visibility.Visible : Visibility.Collapsed;
        ParticleScene.IsAnimationEnabled = _settings.EnableParticles;
        TxtCustomIconPath.Text = _settings.CustomIconPath;

        // Engine
        bool unlimited = _settings.FpsLimit == 0;
        ChkUnlimitedFps.IsChecked = unlimited;
        SliderFps.IsEnabled = !unlimited;
        SliderFps.Value = Math.Clamp(unlimited ? 144 : _settings.FpsLimit, 24, 1000);
        LblFpsValue.Text = unlimited ? "Без лимита" : $"{_settings.FpsLimit} FPS";
        SliderQuality.Value = Math.Clamp(_settings.GraphicsQualityLevel, 0, 10);
        LblQualityValue.Text = _settings.GraphicsQualityLevel == 0 ? "Авто" : $"{_settings.GraphicsQualityLevel} / 10";
        ChkShowFps.IsChecked = _settings.ShowFpsCounter;
        SelectComboText(CmbRenderMode, _settings.RenderingMode);
        SelectComboText(CmbMsaa, _settings.MsaaSamples);
        SelectComboText(CmbLighting, _settings.LightingTechnology);
        SelectComboText(CmbTextureQuality, _settings.TextureQuality);
        ChkDisableShadows.IsChecked = _settings.DisableShadows;
        ChkDisablePostFx.IsChecked = _settings.DisablePostFx;
        ChkDisableGrass.IsChecked = _settings.DisableGrass;
        ChkOldEscMenu.IsChecked = _settings.OldEscMenu;
        ChkDisableTelemetry.IsChecked = _settings.DisableTelemetry;
        ChkDisableCrash.IsChecked = _settings.DisableCrashHandler;
        ChkNetworkMtu.IsChecked = _settings.OptimizeNetworkMtu;

        // Integrations
        ChkActivityTracking.IsChecked = _settings.ActivityTracking;
        ChkServerLocation.IsChecked = _settings.QueryServerLocation;
        ChkDiscordRpc.IsChecked = _settings.DiscordRpcEnabled;
        ChkDiscordGameName.IsChecked = _settings.DiscordDisplayGameName;
        ChkDiscordJoin.IsChecked = _settings.DiscordAllowJoining;
        ChkDiscordAccount.IsChecked = _settings.DiscordShowAccount;
        ChkDiscordIdle.IsChecked = _settings.DiscordHideWhenIdle;
        TxtDiscordStatus.Text = _settings.DiscordCustomStatus;
        ChkGameHistory.IsChecked = _settings.GameHistoryEnabled;
        ChkMultiInstance.IsChecked = _settings.AllowMultiInstance;
        ChkLaunchNotifications.IsChecked = _settings.LaunchNotifications;

        // Modding
        SelectComboText(CmbCursorSet, _settings.CursorSet);
        TxtCustomCursor.Text = _settings.CustomCursorPath;
        SliderCursorSize.Value = Math.Clamp(_settings.CursorSize, 24, 128);
        LblCursorSize.Text = $"{(int)SliderCursorSize.Value} px";
        DeathChoice.SelectedIndex = _settings.OldOofSound ? 2 : _settings.EnabledBuiltinMods.Contains("snd_death") ? 1 : 0;
        UpdateSoundName();
        ChkOldSounds.IsChecked = _settings.OldUiSounds;
        ChkDarkCursor.IsChecked = _settings.DarkCursorEnabled;
        TxtCustomFont.Text = _settings.CustomFontPath;

        // Appearance
        SelectComboText(GameLanguagePicker, _settings.GameLanguage);
        SelectComboText(CmbTheme, _settings.Theme);
        ChkParticles.IsChecked = _settings.EnableParticles;
        ChkShowLogo.IsChecked = _settings.ShowLogoInHeader;

        // Deployment
        TxtCustomRobloxPath.Text = _settings.CustomRobloxPath;
        ChkShowSplash.IsChecked = _settings.ShowSplashScreen;
        ChkAutoApply.IsChecked = _settings.AutoApplyFlagsOnLaunch;
        ChkConfirmLaunch.IsChecked = _settings.ConfirmLaunch;
        ChkMinimizeOnLaunch.IsChecked = _settings.MinimizeOnLaunch;
        ChkCloseAfterLaunch.IsChecked = _settings.CloseAfterLaunch;

        // Tray & Behaviour
        ChkEnableTray.IsChecked = _settings.EnableTrayIcon;
        ChkMinimizeToTray.IsChecked = _settings.MinimizeToTray;
        ChkBackupSettings.IsChecked = _settings.BackupClientSettings;
        ChkCleanCache.IsChecked = _settings.CleanOldVersionsCache;

        _fastFlags.Clear();
        foreach (var flag in _settings.CustomFastFlags)
            _fastFlags.Add(flag);

        _settings.EnabledBuiltinMods ??= new();
        _settings.EnabledBuiltinMods.RemoveAll(id => !BuiltinMods.All.Any(m => m.Id == id));
        _settings.Favorites ??= new();
        _settings.Favorites.RemoveAll(id => !BuiltinMods.All.Any(m => m.Id == id));
        LoadStudio();
        BuildBuiltinMods();

        _loadingUi = false;
        RefreshJsonPreview();
    }

    private void SaveSettingsFromUi()
    {
        if (_loadingUi) return;

        bool prevTray = _settings.EnableTrayIcon;
        string prevTheme = _settings.Theme;

        _settings.DisplayName = string.IsNullOrWhiteSpace(TxtDisplayName.Text) ? Environment.UserName : TxtDisplayName.Text.Trim();
        HeaderUserName.Text = _settings.DisplayName;
        UserInitialText.Text = _settings.DisplayName[..1].ToUpperInvariant();

        // Engine
        _settings.FpsLimit = ChkUnlimitedFps.IsChecked == true ? 0 : (int)SliderFps.Value;
        _settings.GraphicsQualityLevel = (int)SliderQuality.Value;
        _settings.ShowFpsCounter = ChkShowFps.IsChecked == true;
        _settings.RenderingMode = GetComboText(CmbRenderMode, "По умолчанию");
        _settings.MsaaSamples = GetComboText(CmbMsaa, "По умолчанию");
        _settings.LightingTechnology = GetComboText(CmbLighting, "По умолчанию");
        _settings.TextureQuality = GetComboText(CmbTextureQuality, "По умолчанию");
        _settings.DisableShadows = ChkDisableShadows.IsChecked == true;
        _settings.DisablePostFx = ChkDisablePostFx.IsChecked == true;
        _settings.DisableGrass = ChkDisableGrass.IsChecked == true;
        _settings.OldEscMenu = ChkOldEscMenu.IsChecked == true;
        _settings.DisableTelemetry = ChkDisableTelemetry.IsChecked == true;
        _settings.DisableCrashHandler = ChkDisableCrash.IsChecked == true;
        _settings.OptimizeNetworkMtu = ChkNetworkMtu.IsChecked == true;

        // Integrations
        _settings.ActivityTracking = ChkActivityTracking.IsChecked == true;
        _settings.QueryServerLocation = ChkServerLocation.IsChecked == true;
        _settings.DiscordRpcEnabled = ChkDiscordRpc.IsChecked == true;
        _settings.DiscordDisplayGameName = ChkDiscordGameName.IsChecked == true;
        _settings.DiscordAllowJoining = ChkDiscordJoin.IsChecked == true;
        _settings.DiscordShowAccount = ChkDiscordAccount.IsChecked == true;
        _settings.DiscordHideWhenIdle = ChkDiscordIdle.IsChecked == true;
        _settings.DiscordCustomStatus = TxtDiscordStatus.Text;
        _settings.GameHistoryEnabled = ChkGameHistory.IsChecked == true;
        _settings.AllowMultiInstance = ChkMultiInstance.IsChecked == true;
        _settings.LaunchNotifications = ChkLaunchNotifications.IsChecked == true;

        // Modding
        _settings.CursorSet = GetComboText(CmbCursorSet, "По умолчанию");
        _settings.CustomCursorPath = TxtCustomCursor.Text.Trim();
        _settings.CursorSize = (int)SliderCursorSize.Value;
        _settings.OldOofSound = DeathChoice.SelectedIndex == 2;
        _settings.OldUiSounds = ChkOldSounds.IsChecked == true;
        _settings.DarkCursorEnabled = ChkDarkCursor.IsChecked == true;
        var font = TxtCustomFont.Text.Trim();
        if (font != _settings.CustomFontPath && (font.Length == 0 || File.Exists(font)))
        {
            _settings.CustomFontPath = font;
            ApplyUserMods();
        }
        UpdateCursorPreview();

        // Appearance
        _settings.GameLanguage = GetComboText(GameLanguagePicker, "По умолчанию");
        _settings.Theme = GetComboText(CmbTheme, "Сине-белая");
        _settings.EnableParticles = ChkParticles.IsChecked == true;
        _settings.ShowLogoInHeader = ChkShowLogo.IsChecked == true;
        ParticleScene.IsAnimationEnabled = _settings.EnableParticles;
        LogoBadge.Visibility = _settings.ShowLogoInHeader ? Visibility.Visible : Visibility.Collapsed;

        // Deployment
        _settings.CustomRobloxPath = TxtCustomRobloxPath.Text.Trim();
        _settings.ShowSplashScreen = ChkShowSplash.IsChecked == true;
        _settings.AutoApplyFlagsOnLaunch = ChkAutoApply.IsChecked == true;
        _settings.ConfirmLaunch = ChkConfirmLaunch.IsChecked == true;
        _settings.MinimizeOnLaunch = ChkMinimizeOnLaunch.IsChecked == true;
        _settings.CloseAfterLaunch = ChkCloseAfterLaunch.IsChecked == true;

        // Tray & Behaviour
        _settings.EnableTrayIcon = ChkEnableTray.IsChecked == true;
        _settings.MinimizeToTray = ChkMinimizeToTray.IsChecked == true;
        _settings.BackupClientSettings = ChkBackupSettings.IsChecked == true;
        _settings.CleanOldVersionsCache = ChkCleanCache.IsChecked == true;

        _settings.CustomFastFlags = _fastFlags.ToList();

        // Debounce disk writes: dragging a slider must not serialize settings dozens of times.
        SettingsSavedHint.Text = "Сохранение…";
        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();

        if (prevTray != _settings.EnableTrayIcon)
            SetupCustomTrayIcon();

        // Avoid rebuilding brushes and rescanning Roblox folders on every control change.
        if (!string.Equals(prevTheme, _settings.Theme, StringComparison.Ordinal))
            ApplyThemeVisuals();
    }

    private void ApplyCustomIconVisuals()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_settings.CustomIconPath) && File.Exists(_settings.CustomIconPath))
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(_settings.CustomIconPath, UriKind.Absolute);
                bmp.EndInit();
                HeaderLogoImage.Source = bmp;
                PreviewIconImage.Source = bmp;
                Icon = bmp;
            }
            else
            {
                var defaultUri = new Uri("pack://application:,,,/logo.png");
                var bmp = new BitmapImage(defaultUri);
                HeaderLogoImage.Source = bmp;
                PreviewIconImage.Source = bmp;
                Icon = bmp;
            }
        }
        catch { }

        if (_trayIcon is not null)
            _trayIcon.Icon = LoadWindowsIconForTray();
    }

    private void BrowseCustomIcon_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите иконку лаунчера",
            Filter = "Изображения и иконки (*.png;*.ico;*.jpg)|*.png;*.ico;*.jpg"
        };
        if (dialog.ShowDialog() == true)
        {
            _settings.CustomIconPath = dialog.FileName;
            TxtCustomIconPath.Text = dialog.FileName;
            _settings.Save();
            ApplyCustomIconVisuals();
            SettingsSavedHint.Text = "Иконка обновлена";
        }
    }

    private void ResetCustomIcon_Click(object sender, RoutedEventArgs e)
    {
        _settings.CustomIconPath = string.Empty;
        TxtCustomIconPath.Text = string.Empty;
        _settings.Save();
        ApplyCustomIconVisuals();
        SettingsSavedHint.Text = "Иконка сброшена";
    }

    // ================================================================
    // SETTING HANDLERS
    // ================================================================
    private void SettingControl_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && !_loadingUi) SaveSettingsFromUi();
    }

    private void SettingCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && !_loadingUi) SaveSettingsFromUi();
    }

    private void SettingText_Changed(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded && !_loadingUi) SaveSettingsFromUi();
    }

    private void FpsSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || _loadingUi || LblFpsValue is null || SliderFps is null || ChkUnlimitedFps is null) return;
        LblFpsValue.Text = ChkUnlimitedFps.IsChecked == true ? "Без лимита" : $"{(int)SliderFps.Value} FPS";
        SaveSettingsFromUi();
    }

    private void UnlimitedFps_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _loadingUi || SliderFps is null || LblFpsValue is null || ChkUnlimitedFps is null) return;
        bool unlimited = ChkUnlimitedFps.IsChecked == true;
        SliderFps.IsEnabled = !unlimited;
        LblFpsValue.Text = unlimited ? "Без лимита" : $"{(int)SliderFps.Value} FPS";
        SaveSettingsFromUi();
    }

    private void QualitySlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || _loadingUi || LblQualityValue is null || SliderQuality is null) return;
        int q = (int)SliderQuality.Value;
        LblQualityValue.Text = q == 0 ? "Авто" : $"{q} / 10";
        SaveSettingsFromUi();
    }

    private void CursorSizeSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded || _loadingUi || LblCursorSize is null || SliderCursorSize is null) return;
        int size = (int)SliderCursorSize.Value;
        LblCursorSize.Text = $"{size} px";
        _settings.CursorSize = size;
        UpdateCursorPreview();
        SaveSettingsFromUi();
    }

    private void SaveAndApply_Click(object sender, RoutedEventArgs e)
    {
        SaveSettingsFromUi();
        var (ok, msg, _) = RobloxService.ApplySettingsToOfficialRoblox(_settings);
        var (cOk, cMsg) = ModService.ApplyCursorPreset(_settings);
        SettingsSavedHint.Text = ok ? "✓ Настройки и курсор применены" : "Roblox не найден";
        if (LblCursorStatus is not null) LblCursorStatus.Text = cMsg;
        ShowToast(cOk ? $"{msg} • {cMsg}" : msg);
        RefreshJsonPreview();
        if (!ok)
            MessageBox.Show(msg, "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ApplyCursorNow_Click(object sender, RoutedEventArgs e)
    {
        SaveSettingsFromUi();
        var (ok, msg) = ModService.ApplyCursorPreset(_settings);
        LblCursorStatus.Text = msg;
        SettingsSavedHint.Text = ok ? "✓ Курсор применён" : "Ошибка курсора";
        ShowToast(msg);
        UpdateCursorPreview();
    }

    private void BrowseCustomCursor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите PNG-изображение курсора",
            Filter = "PNG изображения (*.png)|*.png"
        };
        if (dialog.ShowDialog() == true)
        {
            _settings.CustomCursorPath = dialog.FileName;
            TxtCustomCursor.Text = dialog.FileName;
            SelectComboText(CmbCursorSet, "Пользовательский");
            _settings.CursorSet = "Пользовательский";
            _settings.Save();
            UpdateCursorPreview();
            var (_, msg) = ModService.ApplyCursorPreset(_settings);
            LblCursorStatus.Text = msg;
        }
    }

    private void UpdateCursorPreview()
    {
        if (CursorPreviewImage is null) return;
        try
        {
            byte[] png = ModService.RenderPreviewPngBytes(_settings.CursorSet, _settings.DarkCursorEnabled, _settings.CursorSize, _settings.CustomCursorPath);
            using var ms = new MemoryStream(png);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            CursorPreviewImage.Source = bmp;
            // Scale preview box visually so user sees cursor size change live!
            double previewPx = Math.Clamp(_settings.CursorSize * 0.62, 18, 52);
            CursorPreviewImage.Width = previewPx;
            CursorPreviewImage.Height = previewPx;
        }
        catch { }
    }

    private void PresetDefault_Click(object sender, RoutedEventArgs e) => ApplyEnginePreset("По умолчанию");
    private void PresetMaxFps_Click(object sender, RoutedEventArgs e) => ApplyEnginePreset("Максимум FPS");
    private void PresetEco_Click(object sender, RoutedEventArgs e) => ApplyEnginePreset("Экономия ресурсов");
    private void PresetBalance_Click(object sender, RoutedEventArgs e) => ApplyEnginePreset("Баланс");
    private void PresetUltra_Click(object sender, RoutedEventArgs e) => ApplyEnginePreset("Ультра графика");

    private void ApplyEnginePreset(string name)
    {
        _settings.ApplyPreset(name);
        LoadSettingsIntoUi();
        _settings.Save();
        var (_, msg, _) = RobloxService.ApplySettingsToOfficialRoblox(_settings);
        SettingsSavedHint.Text = $"Пресет «{name}» применён";
        ShowToast(msg);
    }

    // ================================================================
    // FASTFLAGS EDITOR
    // ================================================================
    private void AddFlag_Click(object sender, RoutedEventArgs e)
    {
        string name = TxtFlagName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;

        var existing = _fastFlags.FirstOrDefault(f => f.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) _fastFlags.Remove(existing);

        _fastFlags.Add(new FastFlagEntry { Name = name, Value = TxtFlagValue.Text.Trim(), Type = GetComboText(CmbFlagType, "Bool") });
        TxtFlagName.Text = string.Empty;
        SaveSettingsFromUi();
        RefreshJsonPreview();
    }

    private void RemoveFlag_Click(object sender, RoutedEventArgs e)
    {
        if (ListFastFlags.SelectedItem is FastFlagEntry entry)
        {
            _fastFlags.Remove(entry);
            SaveSettingsFromUi();
            RefreshJsonPreview();
        }
    }

    private void ClearFlags_Click(object sender, RoutedEventArgs e)
    {
        _fastFlags.Clear();
        SaveSettingsFromUi();
        RefreshJsonPreview();
    }

    private void RefreshJsonPreview_Click(object sender, RoutedEventArgs e) => RefreshJsonPreview();

    private void RefreshJsonPreview()
    {
        if (TxtRawJson is null) return;
        TxtRawJson.Text = RobloxService.BuildFastFlagsObject(_settings)
            .ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private void ImportRawJson_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var node = JsonNode.Parse(TxtRawJson.Text) as JsonObject;
            if (node is null) return;
            foreach (var kv in node)
            {
                string val = kv.Value?.ToJsonString().Trim('"') ?? "";
                string type = kv.Value is JsonValue jv
                    ? (jv.TryGetValue<bool>(out _) ? "Bool" : (jv.TryGetValue<int>(out _) ? "Int" : "String"))
                    : "String";

                var existing = _fastFlags.FirstOrDefault(f => f.Name.Equals(kv.Key, StringComparison.OrdinalIgnoreCase));
                if (existing is not null) _fastFlags.Remove(existing);
                _fastFlags.Add(new FastFlagEntry { Name = kv.Key, Value = val, Type = type });
            }
            SaveSettingsFromUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка JSON:\n{ex.Message}", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ================================================================
    // MODS / DEPLOYMENT / RESET
    // ================================================================
    private void ApplyUserMods()
    {
        try { UserMods.Apply(_settings); }
        catch (Exception ex)
        {
            MessageBox.Show("Не получилось. Закрой Roblox и попробуй снова.\n" + ex.Message, "BetterBlox");
        }
    }

    private void UpdateSoundName()
    {
        ((ComboBoxItem)DeathChoice.Items[2]).Content = DeathChoice.SelectedIndex == 2
            ? Path.GetFileName(_settings.DeathSoundPath) : "Выбрать файл…";
    }

    private void DeathChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingUi || !IsLoaded) return;
        int previous = _settings.OldOofSound ? 2 : _settings.EnabledBuiltinMods.Contains("snd_death") ? 1 : 0;
        if (DeathChoice.SelectedIndex == 2)
        {
            var dialog = new OpenFileDialog { Filter = "OGG|*.ogg" };
            if (dialog.ShowDialog() != true)
            {
                _loadingUi = true;
                DeathChoice.SelectedIndex = previous;
                _loadingUi = false;
                return;
            }
            _settings.DeathSoundPath = dialog.FileName;
        }
        _settings.EnabledBuiltinMods.RemoveAll(id => id == "snd_death");
        if (DeathChoice.SelectedIndex == 1) _settings.EnabledBuiltinMods.Add("snd_death");
        UpdateSoundName();
        SaveSettingsFromUi();
        ApplyUserMods();
        BuildBuiltinMods();
    }

    private void OwnSounds_Click(object sender, RoutedEventArgs e)
    {
        if (ChkOldSounds.IsChecked == true)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Папка со звуками (имена как у Roblox)" };
            if (dialog.ShowDialog() == true) _settings.SoundsFolderPath = dialog.FolderName;
            else ChkOldSounds.IsChecked = false;
        }
        SaveSettingsFromUi();
        ApplyUserMods();
    }

    private void BrowseFont_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Выберите шрифт", Filter = "Шрифты (*.ttf;*.otf)|*.ttf;*.otf" };
        if (dialog.ShowDialog() == true) TxtCustomFont.Text = dialog.FileName;
    }

    private static string ModBackupRoot => Path.Combine(LauncherSettings.ModsFolderPath, "..", "Backups", "AssetMods");

    private void OpenModCategory_Click(object sender, RoutedEventArgs e)
    {
        string category = (sender as FrameworkElement)?.Tag?.ToString() ?? "Прочее";
        string folder = Path.Combine(LauncherSettings.ModsFolderPath, category);
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo("explorer.exe", folder) { UseShellExecute = true });
    }

    private void InstallModZip_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Выберите ZIP-пакет мода Roblox", Filter = "ZIP-архив (*.zip)|*.zip" };
        if (dialog.ShowDialog() != true) return;

        var exes = RobloxService.FindAllOfficialPlayerExecutables(_settings.CustomRobloxPath);
        if (exes.Count == 0)
        {
            MessageBox.Show("Официальный Roblox Player не найден. Установите Roblox или укажите путь к нему.", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int installed = 0;
        try
        {
            using var archive = ZipFile.OpenRead(dialog.FileName);
            foreach (string exe in exes)
            {
                string? versionDir = Path.GetDirectoryName(exe);
                if (string.IsNullOrWhiteSpace(versionDir) || !Directory.Exists(versionDir)) continue;
                string versionName = Path.GetFileName(versionDir);

                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.Name)) continue;
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
                    if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Any(part => part == ".."))
                        throw new InvalidDataException($"Недопустимый путь в архиве: {entry.FullName}");

                    string destination = Path.GetFullPath(Path.Combine(versionDir, relative));
                    string root = Path.GetFullPath(versionDir) + Path.DirectorySeparatorChar;
                    if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"Путь выходит за папку Roblox: {entry.FullName}");

                    string backup = Path.Combine(ModBackupRoot, versionName, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    if (File.Exists(destination) && !File.Exists(backup))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                        File.Copy(destination, backup, false);
                    }
                    using var input = entry.Open();
                    using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
                    input.CopyTo(output);
                    string manifest = Path.Combine(ModBackupRoot, versionName, ".betterblox-installed.txt");
                    Directory.CreateDirectory(Path.GetDirectoryName(manifest)!);
                    File.AppendAllLines(manifest, new[] { relative });
                    installed++;
                }
            }
            MessageBox.Show($"Мод установлен. Записано файлов: {installed}. Перезапустите Roblox, чтобы проверить изменения.", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось установить мод:\n{ex.Message}\n\nЕсли архив содержит папку-обёртку, перепакуйте его так, чтобы папка content или другой целевой путь находился в корне ZIP.", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenModsFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(LauncherSettings.ModsFolderPath);
        Process.Start(new ProcessStartInfo("explorer.exe", LauncherSettings.ModsFolderPath) { UseShellExecute = true });
    }

    private void ResetMods_Click(object sender, RoutedEventArgs e)
    {
        int restoredAssets = 0;
        try
        {
            foreach (var id in _settings.EnabledBuiltinMods) BuiltinMods.Disable(id, _settings);
            _settings.EnabledBuiltinMods.Clear();
            UserMods.RestoreAll(_settings);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Закрой Roblox и попробуй снова.\n" + ex.Message, "BetterBlox");
            return;
        }
        var exes = RobloxService.FindAllOfficialPlayerExecutables(_settings.CustomRobloxPath);
        foreach (string exe in exes)
        {
            string? versionDir = Path.GetDirectoryName(exe);
            if (string.IsNullOrWhiteSpace(versionDir)) continue;
            string versionBackup = Path.Combine(ModBackupRoot, Path.GetFileName(versionDir));
            if (!Directory.Exists(versionBackup)) continue;
            string manifest = Path.Combine(versionBackup, ".betterblox-installed.txt");
            if (File.Exists(manifest))
            {
                foreach (string relative in File.ReadAllLines(manifest).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(relative) || relative.Split(Path.DirectorySeparatorChar).Any(part => part == "..")) continue;
                    string destination = Path.GetFullPath(Path.Combine(versionDir, relative));
                    string root = Path.GetFullPath(versionDir) + Path.DirectorySeparatorChar;
                    if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                    string backup = Path.Combine(versionBackup, relative);
                    try
                    {
                        if (File.Exists(backup)) File.Copy(backup, destination, true);
                        else if (File.Exists(destination)) File.Delete(destination);
                        restoredAssets++;
                    }
                    catch { }
                }
                File.Delete(manifest);
            }
        }
        _settings.CursorSet = "По умолчанию";
        _settings.CustomCursorPath = string.Empty;
        _settings.OldOofSound = false;
        _settings.OldUiSounds = false;
        _settings.DarkCursorEnabled = false;
        _settings.CustomFontPath = string.Empty;
        LoadSettingsIntoUi();
        _settings.Save();
        var (_, msg) = ModService.RestoreDefaultCursors(_settings);
        LblCursorStatus.Text = $"{msg} Восстановлено файлов модов: {restoredAssets}.";
        UpdateCursorPreview();
    }

    private void BrowseRobloxExe_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Выберите официальный RobloxPlayerBeta.exe", Filter = "RobloxPlayerBeta.exe|RobloxPlayerBeta.exe" };
        if (dialog.ShowDialog() == true)
        {
            if (dialog.FileName.Contains("Froststrap", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Нельзя выбирать Froststrap!", "BetterBlox", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            TxtCustomRobloxPath.Text = dialog.FileName;
            RefreshRobloxInfo();
        }
    }

    private void ClearCustomRobloxPath_Click(object sender, RoutedEventArgs e)
    {
        TxtCustomRobloxPath.Text = string.Empty;
        RefreshRobloxInfo();
    }

    private void OpenVersionsFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(RobloxService.OfficialVersionsRoot);
        Process.Start(new ProcessStartInfo("explorer.exe", RobloxService.OfficialVersionsRoot) { UseShellExecute = true });
    }

    private void ResetAllSettings_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Сбросить все настройки BetterBlox?", "BetterBlox",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        _settings = new LauncherSettings();
        _settings.Save();
        LoadSettingsIntoUi();
        ApplyThemeVisuals();
        ApplyCustomIconVisuals();
        SetupCustomTrayIcon();
        RefreshRobloxInfo();
    }

    private void ShowToast(string message) => HomeToast.Text = message;

    private static void SelectComboText(ComboBox combo, string value)
    {
        foreach (object item in combo.Items)
        {
            if (item is ComboBoxItem cbi && string.Equals(cbi.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
            {
                combo.SelectedItem = cbi;
                return;
            }
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private static string GetComboText(ComboBox combo, string fallback)
    {
        if (combo.SelectedItem is ComboBoxItem cbi && cbi.Content is not null)
            return cbi.Tag as string ?? cbi.Content.ToString() ?? fallback;
        return fallback;
    }
}


