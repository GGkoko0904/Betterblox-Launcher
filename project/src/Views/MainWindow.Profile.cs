using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BetterBlox.Services;

namespace BetterBlox;

public partial class MainWindow
{
    private CancellationTokenSource? _profileRequest;
    private PublicProfile? _profile;
    private string? _profileMessage;

    private string L(string ru, string en) => _settings.Language == "English" ? en : ru;

    private DateTime lastCheck;
    private async void CheckActiveProfile(object? sender, EventArgs e)
    {
        if (!IsLoaded || _profileRequest != null || _settings.ProfileId > 0 ||
            DateTime.UtcNow - lastCheck < TimeSpan.FromSeconds(15)) return;
        lastCheck = DateTime.UtcNow;
        long id = await Task.Run(() => AvatarService.LastPlayer(Path.Combine(RobloxService.OfficialRobloxRoot, "logs")));
        if (IsLoaded && _settings.ProfileId == 0 && _profileRequest == null && id != (_profile?.Id ?? 0))
            await LoadProfileAsync();
    }

    private void OpenGraphics(object sender, RoutedEventArgs e)
    {
        SubTabEngine.IsChecked = true;
        OpenSettings_Click(sender, e);
    }

    private void UpdateDashboard()
    {
        HeroStatusBadge.Text = _playerInfo.IsInstalled
            ? L("Roblox установлен", "Roblox installed")
            : L("Требуется установка Roblox", "Roblox installation required");
        HeroSubtitle.Text = _playerInfo.IsInstalled
            ? "Roblox Player  ·  " + _playerInfo.VersionName
            : L("При первом запуске Betterblox скачает официальный Roblox.",
                "Betterblox will download the official Roblox client on first launch.");
        FrameValue.Text = _settings.FpsLimit == 0 ? L("Без лимита FPS", "Unlimited FPS") : $"{_settings.FpsLimit} FPS";
        ModValue.Text = L("Включено", "Enabled") + "  ·  " + _settings.EnabledBuiltinMods.FindAll(id=>id!="snd_death").Count;
        StudioValue.Text = _studioInfo.IsInstalled ? L("Открыть", "Open Studio") : L("Не установлена", "Not installed");
        if (string.IsNullOrWhiteSpace(_settings.PlayLabel) || _settings.PlayLabel == "Играть")
            PlayText.Text = L("Играть", "Play");
    }

    private void UpdateProfileLabels()
    {
        var name = _profile?.DisplayName;
        WelcomeName.Text = name ?? "Betterblox";
        WelcomeName.FontSize = WelcomeName.Text.Length > 14 ? 35 : 52;
        WelcomeName.ToolTip = WelcomeName.Text;
        HeaderUserName.Text = _profile?.Name ?? L("Выбрать профиль", "Choose profile");
        UserInitialText.Text = _profile == null ? "+" : _profile.Name[..1].ToUpperInvariant();
        ProfileButton.ToolTip = L("Выбрать профиль Roblox", "Choose Roblox profile");
        ProfileInfo.Text = _profileMessage ?? (_profile == null
            ? L("Выбери профиль, чтобы увидеть свой аватар", "Choose a profile to see your avatar")
            : "@" + _profile.Name + "   ·   " + (_settings.ProfileId > 0
                ? L("Выбран вручную", "Selected profile") : L("Последний вход на ПК", "Last seen on this PC")));
        AvatarPlaceholder.Visibility = AvatarArt.Source == null ? Visibility.Visible : Visibility.Collapsed;
    }

    private async Task LoadProfileAsync(string? input = null)
    {
        lastCheck = DateTime.UtcNow;
        _cloudRequest?.Cancel();
        _profileRequest?.Cancel();
        using var request = new CancellationTokenSource();
        _profileRequest = request;
        var token = request.Token;
        _profileMessage = L("Загружаю профиль…", "Loading profile…");
        UpdateProfileLabels();
        try
        {
            long id = _settings.ProfileId;
            if (input == "" || (input == null && id <= 0))
            {
                id = await Task.Run(() => AvatarService.LastPlayer(Path.Combine(RobloxService.OfficialRobloxRoot, "logs")), token);
                token.ThrowIfCancellationRequested();
                if (input == "") _settings.ProfileId = 0;
                if (_profile?.Id != id)
                {
                    _profile = null;
                    SetAvatar(null, null);
                }
            }
            if (string.IsNullOrEmpty(input) && id <= 0)
            {
                _profileMessage = null;
                return;
            }
            var next = await AvatarService.Lookup(string.IsNullOrEmpty(input) ? id.ToString() : input, token);
            token.ThrowIfCancellationRequested();
            if (next == null)
            {
                _profileMessage = L("Профиль не найден. Проверь ник или ID.", "Profile not found. Check the username or ID.");
                return;
            }
            if (_profile?.Id != next.Id) SetAvatar(null, null);
            _profile = next;
            if (!string.IsNullOrEmpty(input)) _settings.ProfileId = next.Id;
            _profileMessage = null;
            UpdateProfileLabels();
            var image = await AvatarService.Avatar(next.Id, token);
            token.ThrowIfCancellationRequested();
            var shape = image == null ? null : await Task.Run(() => AvatarMesh.Sculpt(image), token);
            token.ThrowIfCancellationRequested();
            SetAvatar(image, shape);
            if (image == null)
                _profileMessage = L("Аватар пока недоступен. Обнови профиль.", "Avatar unavailable. Refresh the profile.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            _profileMessage = L("Ошибка загрузки. Нажми ↻, чтобы повторить.", "Could not load profile. Press ↻ to retry.");
        }
        finally
        {
            if (_profileRequest == request)
            {
                _profileRequest = null;
                UpdateProfileLabels();
                if (input != null)
                {
                    _settingsSaveTimer.Stop();
                    _settingsSaveTimer.Start();
                }
            }
        }
    }

    private void ProfileHeader(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        EditProfile(sender, e);
    }

    private async void EditProfile(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel { Margin = new Thickness(28) };
        var dialog = new Window
        {
            Title = L("Профиль Roblox", "Roblox profile"), Owner = this, Width = 480,
            ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Background = new SolidColorBrush(Color.FromRgb(14, 23, 42)), Foreground = Brushes.White,
            Content = panel
        };
        panel.Children.Add(Caption(dialog.Title, 23));
        panel.Children.Add(new TextBlock
        {
            Text = L("Укажи ник или ID, чтобы показать аватар. Это меняет только профиль на главной странице.",
                "Enter a username or ID to preview an avatar. This only changes the profile shown on the home screen."),
            TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightSteelBlue, Margin = new Thickness(0, 10, 0, 16)
        });
        var field = new TextBox
        {
            Text = _profile?.Name ?? "", Style = (Style)FindResource("ModernTextBoxStyle"),
            MaxLength = 21, Margin = new Thickness(0, 0, 0, 18)
        };
        panel.Children.Add(field);
        string? choice = null;
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var select = ActionButton(L("Показать", "Show avatar"), () =>
        {
            if (string.IsNullOrWhiteSpace(field.Text)) return;
            choice = field.Text.Trim();
            dialog.DialogResult = true;
        });
        select.IsDefault = true;
        buttons.Children.Add(select);
        buttons.Children.Add(ActionButton(L("Найти на этом ПК", "Detect on this PC"), () =>
        {
            choice = "";
            dialog.DialogResult = true;
        }));
        panel.Children.Add(buttons);
        dialog.Loaded += (_, _) => { field.Focus(); field.SelectAll(); };
        if (dialog.ShowDialog() == true) await LoadProfileAsync(choice);
    }
}
