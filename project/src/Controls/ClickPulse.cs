using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BetterBlox.Controls;

internal sealed class ClickPulse : Adorner
{
    internal static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(ClickPulse),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly Point center;
    private readonly double size;
    private readonly bool sparks;
    private readonly Brush tint, glow;
    private readonly Pen rim, light, ray;

    private ClickPulse(FrameworkElement root, Point point, Color accent, bool sparkles, bool launch)
        : base(root)
    {
        IsHitTestVisible = false;
        Focusable = false;
        ClipToBounds = true;
        center = point;
        size = launch ? 66 : 42;
        sparks = sparkles;
        tint = new SolidColorBrush(accent);
        glow = new RadialGradientBrush(Color.FromArgb(95, accent.R, accent.G, accent.B), Colors.Transparent);
        rim = new Pen(tint, 2.2);
        light = new Pen(Brushes.White, 1.3);
        ray = new Pen(tint, 2.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
    }

    internal static void Show(FrameworkElement root, Point center, Color accent, bool sparks, bool launch)
    {
        var layer = AdornerLayer.GetAdornerLayer(root);
        if (layer == null) return;
        var flash = new ClickPulse(root, center, accent, sparks, launch);
        layer.Add(flash);
        var animation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(launch ? 525 : 390));
        animation.Completed += (_, _) => layer.Remove(flash);
        flash.BeginAnimation(ProgressProperty, animation);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double p = (double)GetValue(ProgressProperty);
        double reach = size * (1 - Math.Pow(1 - p, 3));
        double r = 5 + reach * (sparks ? .55 : .83);
        dc.PushOpacity(1 - p);
        dc.DrawEllipse(glow, rim, center, r, r);
        dc.DrawEllipse(null, light, center, r * .8, r * .8);
        if (sparks)
        {
            for (int i = 0; i < 10; i++)
            {
                double angle = .18 + i * Math.Tau / 10;
                var dir = new Vector(Math.Cos(angle), Math.Sin(angle));
                var point = center + dir * (9 + reach * (.85 + .14 * (i % 3)));
                double radius = (1 - p) * (i % 3 + 3);
                if (i % 2 == 0)
                {
                    dc.DrawLine(ray, point - dir * radius, point + dir * radius);
                    dc.DrawEllipse(Brushes.White, null, point + dir * radius, 1.25, 1.25);
                }
                else
                {
                    dc.DrawLine(light, point - new Vector(radius, 0), point + new Vector(radius, 0));
                    dc.DrawLine(light, point - new Vector(0, radius), point + new Vector(0, radius));
                    dc.DrawEllipse(tint, null, point, 1.6, 1.6);
                }
            }
        }
        dc.Pop();
    }
}
