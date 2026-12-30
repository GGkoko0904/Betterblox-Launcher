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


    private DateTime lastCheck, lastAvatarCheck;
    private async void CheckActiveProfile(object? sender, EventArgs e)
    {
        if (!IsLoaded || _profileRequest != null ||
            DateTime.UtcNow - lastCheck < TimeSpan.FromSeconds(15)) return;
        lastCheck = DateTime.UtcNow;
        if (DateTime.UtcNow - lastAvatarCheck > TimeSpan.FromMinutes(3)) { await LoadProfileAsync(); return; }
        if (_settings.ProfileId > 0) return;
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
            ? "Roblox installed"
            : "Roblox installation required";
        HeroSubtitle.Text = _playerInfo.IsInstalled
            ? "Roblox Player  ·  Windows x64"
            : "Betterblox will download the official Roblox client on first launch.";
        FrameValue.Text = _settings.FpsLimit == 0 ? "Unlimited FPS" : $"{_settings.FpsLimit} FPS";
        ModValue.Text = "Enabled" + "  ·  " + _settings.EnabledBuiltinMods.FindAll(id=>id!="snd_death").Count;
        StudioValue.Text = _studioInfo.IsInstalled ? "Open Studio" : "Not installed";
        if (string.IsNullOrWhiteSpace(_settings.PlayLabel) || _settings.PlayLabel == "Play")
            PlayText.Text = "Play";
    }

    private void ClearAvatar()
    {
        AvatarArt.Source = null;
        HeaderPortrait.Source = null;
        UserInitialText.Visibility = Visibility.Visible;
        SetOutfit(null);
    }

    private void UpdateProfileLabels()
    {
        AvatarPlaceholder.Visibility = AvatarArt.Source == null ? Visibility.Visible : Visibility.Collapsed;
        AvatarProfileLink.Visibility = _profile == null ? Visibility.Collapsed : Visibility.Visible;
        var name = _profile?.DisplayName;
        WelcomeName.Text = name ?? "Betterblox";
        WelcomeName.FontSize = WelcomeName.Text.Length > 14 ? 35 : 52;
        WelcomeName.ToolTip = WelcomeName.Text;
        HeaderUserName.Text = _profile?.Name ?? "Choose profile";
        UserInitialText.Text = _profile == null ? "+" : _profile.Name[..1].ToUpperInvariant();
        ProfileButton.ToolTip = "Choose Roblox profile";
        ProfileInfo.Text = _profileMessage ?? (_profile == null
            ? "Choose a profile to see your avatar"
            : "@" + _profile.Name + "   ·   " + (_settings.ProfileId > 0
                ? "Selected profile" : "Last seen on this PC"));

    }

    private async Task LoadProfileAsync(string? input = null)
    {
        lastCheck = DateTime.UtcNow;
        lastAvatarCheck = lastCheck;
        _profileRequest?.Cancel();
        using var request = new CancellationTokenSource();
        _profileRequest = request;
        var token = request.Token;
        _profileMessage = "Loading profile…";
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
                    ClearAvatar();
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
                _profileMessage = "Profile not found. Check the username or ID.";
                return;
            }
            if (_profile?.Id != next.Id) ClearAvatar();
            _profile = next;
            if (!string.IsNullOrEmpty(input)) _settings.ProfileId = next.Id;
            _profileMessage = null;
            UpdateProfileLabels();
            var outfit = AvatarService.Outfit(next.Id, token);
            var portrait = AvatarService.Portrait(next.Id, token);
            var image = await AvatarService.Avatar(next.Id, token);
            token.ThrowIfCancellationRequested();
            if (image != null) AvatarArt.Source = image;
            UpdateProfileLabels();
            var equipment=await outfit;
            token.ThrowIfCancellationRequested();
            SetOutfit(equipment);
            var headshot = await portrait;
            token.ThrowIfCancellationRequested();
            HeaderPortrait.Source=headshot;
            UserInitialText.Visibility=headshot==null?Visibility.Visible:Visibility.Collapsed;
            if (image == null)
                _profileMessage = "Avatar unavailable. Refresh the profile.";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception)
        {
            _profileMessage = "Could not load profile. Press ↻ to retry.";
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
            Title = "Roblox profile", Owner = this, Width = 480,
            ResizeMode = ResizeMode.NoResize, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Background = new SolidColorBrush(Color.FromRgb(14, 23, 42)), Foreground = Brushes.White,
            Content = panel
        };
        panel.Children.Add(Caption(dialog.Title, 23));
        panel.Children.Add(new TextBlock
        {
            Text = "Enter a username or ID to preview an avatar. This only changes the profile shown on the home screen.",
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
        var select = ActionButton("Show avatar", () =>
        {
            if (string.IsNullOrWhiteSpace(field.Text)) return;
            choice = field.Text.Trim();
            dialog.DialogResult = true;
        });
        select.IsDefault = true;
        buttons.Children.Add(select);
        buttons.Children.Add(ActionButton("Detect on this PC", () =>
        {
            choice = "";
            dialog.DialogResult = true;
        }));
        panel.Children.Add(buttons);
        dialog.Loaded += (_, _) => { field.Focus(); field.SelectAll(); };
        if (dialog.ShowDialog() == true) await LoadProfileAsync(choice);
    }
}
