using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace BetterBlox;

public partial class MainWindow
{
    private (Color Base, Color Accent, Brush? Wallpaper, int Tint)? _frostKey;

    private BitmapSource? _frosted;

    private void SelectSurface(object sender, RoutedEventArgs e)
    {
        if (_loadingUi) return;
        _settings.LiquidGlass = GlassChoice.IsChecked == true;
        CommitStyle();
    }

    private static Color Blend(Color a, Color b, double mix, int alpha = 255) =>
        Color.FromArgb((byte)alpha, (byte)(a.R + (b.R - a.R) * mix),
            (byte)(a.G + (b.G - a.G) * mix), (byte)(a.B + (b.B - a.B) * mix));

    private static LinearGradientBrush Gradient(double x, double y, params (double At, Color Color)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(), EndPoint = new Point(x, y) };
        foreach (var (at, color) in stops) brush.GradientStops.Add(new GradientStop(color, at));
        brush.Freeze();
        return brush;
    }

    private void ApplySurface(Color bg, Color accent, Color bright)
    {
        bool glass = _settings.LiquidGlass;
        HeroClassic.Visibility = glass ? Visibility.Collapsed : Visibility.Visible;
        HeroGlass.Visibility = glass ? Visibility.Visible : Visibility.Collapsed;
        GlassArt.Visibility = HeroGlass.Visibility;
        LeftVignette.Opacity = glass ? .42 : 1;
        if (!glass)
        {
            _frosted = null;
            Resources.Remove("FrostedBackdrop");
            GlassArt.Background = null;
            _frostKey = null;
            return;
        }

        Color White(int a) => Color.FromArgb((byte)a, 255, 255, 255);
        int density = Math.Clamp(_settings.PanelAlpha, 72, 100);
        int opacity = 100 + (density - 72) * 3;
        var edge = Gradient(1, .9, (0, White(206)), (.2, White(65)), (.47, White(21)),
            (.77, Scale(bright, 1, 142)), (1, White(65)));
        var panel = Gradient(.26, 1,
            (0, Blend(bg, bright, .25, opacity)), (.22, Blend(bg, bright, .105, opacity)),
            (.76, Scale(bg, .78, (byte)(opacity + 25))), (1, Blend(bg, bright, .12, opacity)));
        Resources["EdgeBrush"] = edge;
        Resources["PanelBrush"] = panel;
        Resources["TintBrush"] = Gradient(.18, 1, (0, Blend(bright, Colors.White, .38, 110)),
            (.45, Scale(accent, 1, 58)), (1, Scale(bright, 1, 92)));
        RootFrame.BorderBrush = TopNavbar.BorderBrush = edge;
        TopNavbar.Background = panel;
        HeroGlass.Background = Gradient(.94, .36, (0, Blend(bg, bright, .14, opacity)),
            (.28, Scale(bg, .63, (byte)(opacity + 18))), (.7, Scale(bg, 1, (byte)(opacity - 62))),
            (1, Blend(bg, bright, .28, opacity - 58)));

        var key = (bg, accent, WallpaperLayer.Background, _settings.Tint);
        if (_frostKey == key) return;
        _frostKey = key;
        var art = CreateWaves(bg, accent);
        GlassArt.Background = art;
        // Render once at half resolution per backdrop, never on particle or mouse updates.
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var bounds = new Rect(0, 0, 560, 340);
            dc.DrawRectangle(art, null, bounds);
            if (WallpaperLayer.Background != null)
            {
                dc.PushOpacity(WallpaperLayer.Opacity);
                dc.DrawRectangle(WallpaperLayer.Background, null, bounds);
                dc.Pop();
            }
        }
        var blurred = new DrawingVisual { Effect = new BlurEffect { Radius = 10 } };
        blurred.Children.Add(visual);
        var bitmap = new RenderTargetBitmap(560, 340, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(blurred);
        bitmap.Freeze();
        _frosted = bitmap;
        if (Scene.ActualWidth > 0) Resources["FrostedBackdrop"] = bitmap;
    }

    // Layered translucent folds in the selected palette.
    private static DrawingBrush CreateWaves(Color bg, Color accent)
    {
        var aqua = Blend(accent, Hex("44F7EC"), .45);
        var iris = Blend(accent, Hex("9A5AFF"), .64);
        var deep = Scale(bg, .54);
        var art = new DrawingGroup();
        using (var dc = art.Open())
        {
            var bounds = new Rect(0, 0, 1120, 680);
            dc.PushClip(new RectangleGeometry(bounds));
            dc.DrawRectangle(Gradient(.92, .48, (0, deep), (.36, Blend(bg, accent, .16)),
                (.78, Blend(bg, iris, .48)), (1, deep)), null, bounds);
            void Fold(string path, Brush fill, Color edge)
            {
                dc.DrawGeometry(fill, new Pen(new SolidColorBrush(edge), 1.6), Geometry.Parse(path));
            }
            Fold("M-20 240 C282 500 462 310 587 82 S930 -97 1190 157 L1190 750 -20 750Z",
                Gradient(.55, .8, (0, Scale(iris, .85)), (.26, deep), (.66, Blend(bg, accent, .65)), (1, bg)), Scale(iris, 1, 185));
            Fold("M-20 510 C260 315 473 635 643 317 S943 -35 1180 80 L1190 760 -20 760Z",
                Gradient(.86, .4, (0, bg), (.44, Blend(bg, accent, .38)), (.62, aqua),
                    (.79, Scale(accent, .62)), (1, deep)), Blend(aqua, Colors.White, .45));
            Fold("M-15 439 C239 334 481 685 679 302 S1045 176 1150 -62 L1150 725 -15 725Z",
                Gradient(.49, .85, (0, Scale(accent, .6)), (.39, deep), (.65, Blend(bg, iris, .52)), (1, deep)), Scale(accent, 1, 172));
            Fold("M-10 497 C300 373 551 866 857 345 C959 172 1100 237 1160 87 L1160 705 -10 705Z",
                Gradient(.98, .16, (0, Scale(accent, .7)), (.44, deep), (.68, Blend(bg, accent, .43)),
                    (.84, iris), (1, Blend(bg, iris, .28))), Blend(iris, Colors.White, .36));
            Fold("M-10 580 C282 454 595 940 924 340 Q1053 170 1150 212 L1150 705 -10 705Z",
                Gradient(.8, .62, (0, bg), (.6, Blend(bg, accent, .31)), (.88, deep), (1, Scale(iris, .68))), Scale(iris, 1, 145));
            dc.Pop();
        }
        var brush = new DrawingBrush(art) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0,0,1120,680) };
        brush.Freeze();
        return brush;
    }
}
