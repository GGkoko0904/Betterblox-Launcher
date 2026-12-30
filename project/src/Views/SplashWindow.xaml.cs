using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MediaColor = System.Windows.Media.Color;

namespace BetterBlox;

public partial class SplashWindow : Window
{
    public SplashWindow(string theme, string? customIconPath)
    {
        InitializeComponent();
        ApplyTheme(theme);
        ApplyIcon(customIconPath);
    }

    public void UpdateProgress(double percent, string status, string detail)
    {
        Dispatcher.Invoke(() =>
        {
            SplashProgress.Value = Math.Clamp(percent, 0, 100);
            StatusText.Text = status;
            DetailText.Text = detail;
        });
    }

    private void ApplyTheme(string theme)
    {
        if (theme == "Midnight")
        {
            var bg = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0), EndPoint = new System.Windows.Point(1, 1) };
            bg.GradientStops.Add(new GradientStop(MediaColor.FromArgb(248, 10, 10, 12), 0));
            bg.GradientStops.Add(new GradientStop(MediaColor.FromArgb(248, 18, 18, 22), 0.55));
            bg.GradientStops.Add(new GradientStop(MediaColor.FromArgb(248, 10, 10, 12), 1));
            SplashRoot.Background = bg;
            SplashRoot.BorderBrush = new SolidColorBrush(MediaColor.FromArgb(110, 165, 170, 182));
            SplashAccent.Foreground = new SolidColorBrush(MediaColor.FromRgb(220, 225, 235));
            SplashProgress.Foreground = new SolidColorBrush(MediaColor.FromRgb(220, 228, 240));
            LogoFrame.BorderBrush = new SolidColorBrush(MediaColor.FromArgb(120, 190, 195, 205));
        }
    }

    private void ApplyIcon(string? customIconPath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(customIconPath) && File.Exists(customIconPath))
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(customIconPath, UriKind.Absolute);
                bmp.EndInit();
                SplashLogo.Source = bmp;
            }
        }
        catch { }
    }

    private void Hide_Click(object sender, RoutedEventArgs e) => Close();
}
