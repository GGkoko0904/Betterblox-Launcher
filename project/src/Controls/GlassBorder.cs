using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BetterBlox.Controls;

// Sample one shared, pre-blurred copy of the window art. Foreground content stays sharp.
public sealed class GlassBorder : Border
{
    private static readonly DependencyProperty FrostProperty = DependencyProperty.Register(
        "Frost", typeof(BitmapSource), typeof(GlassBorder),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public GlassBorder() => SetResourceReference(FrostProperty, "FrostedBackdrop");

    protected override void OnRender(DrawingContext dc)
    {
        if (GetValue(FrostProperty) is BitmapSource image &&
            Window.GetWindow(this) is MainWindow window && window.Scene is { } scene &&
            scene.IsAncestorOf(this) && scene.ActualWidth > 0 && scene.ActualHeight > 0 &&
            ActualWidth > 1 && ActualHeight > 1)
        {
            var origin = TranslatePoint(new Point(), scene);
            double width = ActualWidth / scene.ActualWidth, height = ActualHeight / scene.ActualHeight;
            // A slight magnification makes the edges displace the background like a lens.
            var brush = new ImageBrush(image)
            {
                Viewbox = new Rect(origin.X / scene.ActualWidth + width * .022,
                                   origin.Y / scene.ActualHeight + height * .022, width * .956, height * .956),
                Opacity = .84
            };
            brush.Freeze();
            double radius = CornerRadius.TopLeft;
            dc.DrawRoundedRectangle(brush, null, new Rect(RenderSize), radius, radius);
        }
        base.OnRender(dc);
    }
}
