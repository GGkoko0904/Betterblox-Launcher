using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace BetterBlox.Controls;

public class ParticleSceneControl : FrameworkElement
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(66) };
    private readonly Point[] points = new Point[150];
    private double phase;
    private bool enabled = true;
    public Brush Accent { get; set; } = Brushes.White;
    public double Speed { get; set; }
    public int Stars { get; set; }
    public bool IsAnimationEnabled
    {
        get => enabled;
        set { enabled = value; timer.IsEnabled = IsVisible && enabled; }
    }

    public ParticleSceneControl()
    {
        IsHitTestVisible = false;
        var random = new Random(23);
        for (int i = 0; i < points.Length; i++)
            points[i] = new Point(random.NextDouble(), random.NextDouble());
        IsVisibleChanged += (_, _) => timer.IsEnabled = IsVisible && enabled;
        timer.Tick += (_, _) =>
        {
            if (Speed <= 0 || Stars == 0 || Window.GetWindow(this)?.WindowState == WindowState.Minimized) return;
            phase += Speed * .05;
            InvalidateVisual();
        };
    }

    protected override void OnRender(DrawingContext dc)
    {
        for (int i = 0; i < Math.Min(Stars, points.Length); i++)
        {
            var p = points[i];
            double radius = .75 + .4 * Math.Sin(phase + i);
            dc.PushOpacity(.35);
            dc.DrawEllipse(Accent, null, new Point(p.X * ActualWidth, p.Y * ActualHeight), radius, radius);
            dc.Pop();
        }
    }
}
