using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using BetterBlox.Controls;
using BetterBlox.Services;

namespace BetterBlox;

public partial class MainWindow
{
    private readonly ClickSounds _sounds = new();

    // Handle the routed click once, including keyboard activation and dynamic mod cards.
    internal static void RegisterFeedback() =>
        EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent,
            new RoutedEventHandler(OnButtonClick), true);

    private static void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender != e.OriginalSource || sender is not ButtonBase button ||
            button is not (Button or CheckBox or RadioButton) || !button.IsEnabled) return;
        var window = Window.GetWindow(button);
        if (window == null) return;
        var owner = window as MainWindow ?? window.Owner as MainWindow ?? Application.Current.MainWindow as MainWindow;
        if (owner == null || owner._loadingUi) return;

        var settings = owner._settings;
        if (button == owner.FeedbackOff || (settings.ClickSound == 0 && settings.ClickEffect == 0)) return;
        var cue = button switch
        {
            _ when button == owner.HeroPlayButton || button == owner.CleanPlayButton => ClickCue.Launch,
            RadioButton => ClickCue.Navigate,
            CheckBox check => check.IsChecked == true ? ClickCue.Enable : ClickCue.Disable,
            _ => ClickCue.Tap
        };
        owner._sounds.Play(settings.ClickSound, settings.ClickVolume, cue);
        if (settings.ClickEffect == 0 || !SystemParameters.ClientAreaAnimation) return;

        var root = window == owner ? owner.Scene : window.Content as FrameworkElement;
        if (root == null || !root.IsAncestorOf(button)) return;
        var local = button.IsMouseOver ? Mouse.GetPosition(button)
            : new Point(button.ActualWidth / 2, button.ActualHeight / 2);
        var color = owner.TryFindResource("AccentColor") is Color accent ? accent : Colors.DeepSkyBlue;
        ClickPulse.Show(root, button.TranslatePoint(local, root), color, settings.ClickEffect == 1, cue == ClickCue.Launch);
    }

    private void LoadFeedback()
    {
        ClickSound.SelectedIndex = _settings.ClickSound = Math.Clamp(_settings.ClickSound, 0, 3);
        ClickVolume.Value = _settings.ClickVolume = Math.Clamp(_settings.ClickVolume, 0, 100);
        ClickEffect.SelectedIndex = _settings.ClickEffect = Math.Clamp(_settings.ClickEffect, 0, 2);
        UpdateFeedbackLabel();
    }

    private void DisableFeedback(object sender, RoutedEventArgs e)
    {
        ClickSound.SelectedIndex = 0;
        ClickEffect.SelectedIndex = 0;
    }

    private void UpdateFeedbackLabel()
    {
        FeedbackOff.IsEnabled = TestClick.IsEnabled = _settings.ClickSound != 0 || _settings.ClickEffect != 0;
        ClickLevel.Text = _settings.ClickVolume + "%";
        ClickVolume.IsEnabled = _settings.ClickSound != 0;
        ClickVolume.Opacity = ClickVolume.IsEnabled ? 1 : .4;
    }

    private void FeedbackChanged(object sender, RoutedEventArgs e)
    {
        if (_loadingUi || ClickSound.SelectedIndex < 0 || ClickEffect.SelectedIndex < 0) return;
        _settings.FeedbackConfigured = true;
        _settings.ClickSound = ClickSound.SelectedIndex;
        _settings.ClickVolume = (int)Math.Round(ClickVolume.Value);
        _settings.ClickEffect = ClickEffect.SelectedIndex;
        UpdateFeedbackLabel();
        SettingsSavedHint.Text = "Saving…";
        _settingsSaveTimer.Stop();
        _settingsSaveTimer.Start();
    }
}
