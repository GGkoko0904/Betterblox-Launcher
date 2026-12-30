using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace BetterBlox.Controls;

public class ParticleSceneControl : FrameworkElement
{
    private struct Point3D
    {
        public double X;
        public double Y;
        public double Z;
        public double Tone;     // 0 = deep/shadow, 1 = bright highlight
        public double BaseSize; // base particle size
        public bool IsRing;
    }

    private struct Star
    {
        public double X;
        public double Y;
        public double Size;
        public double Phase;
        public double Speed;
    }

    private readonly List<Point3D> _saturnPoints = new();
    private readonly List<Star> _stars = new();
    private Brush[] _bluePalette;
    private Brush[] _darkPalette;
    private readonly Brush _starBrushBlue;
    private readonly Brush _starBrushWhite;

    private double _angle;
    private TimeSpan _lastRenderTime = TimeSpan.MinValue;
    private bool _running;
    private bool _isMonochromeTheme;

    public int Scene, Stars;
    public double Speed, PlanetScale;
    private Color accent;
    public void Recolor(Color c)
    {
        if (accent == c) return;
        accent = c;
        for (int i=0; i<_bluePalette.Length; i++)
        {
            double t = i / 23.0;
            byte Mix(byte channel) => (byte)(t < .67 ? channel * (.28 + t) : channel + (255-channel)*(t-.67)/.33);
            _bluePalette[i] = new SolidColorBrush(Color.FromRgb(Mix(c.R), Mix(c.G), Mix(c.B)));
            _bluePalette[i].Freeze();
        }
    }

    public bool IsAnimationEnabled { get; set; } = true;

    public bool IsMonochromeTheme
    {
        get => _isMonochromeTheme;
        set
        {
            if (_isMonochromeTheme == value) return;
            _isMonochromeTheme = value;
            InvalidateVisual();
        }
    }

    public ParticleSceneControl()
    {
        IsHitTestVisible = false;

        _bluePalette = BuildBlueWhitePalette(24);
        _darkPalette = BuildMonochromePalette(24);

        _starBrushBlue = new SolidColorBrush(Color.FromArgb(165, 196, 228, 255));
        _starBrushBlue.Freeze();
        _starBrushWhite = new SolidColorBrush(Color.FromArgb(170, 232, 238, 245));
        _starBrushWhite.Freeze();

        var rng = new Random(202607);
        GenerateDetailedSaturn(rng);
        GenerateStars(rng);

        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
    }

    private static Brush[] BuildBlueWhitePalette(int steps)
    {
        var brushes = new Brush[steps];
        for (int i = 0; i < steps; i++)
        {
            double t = i / (double)(steps - 1);
            byte r, g, b;
            if (t < 0.45)
            {
                double k = t / 0.45;
                r = (byte)(18 + k * 42);
                g = (byte)(72 + k * 102);
                b = (byte)(185 + k * 65);
            }
            else if (t < 0.8)
            {
                double k = (t - 0.45) / 0.35;
                r = (byte)(60 + k * 115);
                g = (byte)(174 + k * 62);
                b = 255;
            }
            else
            {
                double k = (t - 0.8) / 0.2;
                r = (byte)(175 + k * 80);
                g = (byte)(236 + k * 19);
                b = 255;
            }
            byte a = (byte)(78 + t * 177);
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            brushes[i] = brush;
        }
        return brushes;
    }

    private static Brush[] BuildMonochromePalette(int steps)
    {
        var brushes = new Brush[steps];
        for (int i = 0; i < steps; i++)
        {
            double t = i / (double)(steps - 1);
            byte v = (byte)(55 + t * 200);
            byte a = (byte)(70 + t * 185);
            var brush = new SolidColorBrush(Color.FromArgb(a, v, v, v));
            brush.Freeze();
            brushes[i] = brush;
        }
        return brushes;
    }

    private void GenerateDetailedSaturn(Random rng)
    {
        // 1. Dense banded Saturn sphere with subtle atmospheric limb lighting
        for (int i = 0; i < 2050; i++)
        {
            double u = rng.NextDouble();
            double v = rng.NextDouble();
            double theta = u * Math.PI * 2.0;
            double phi = Math.Acos(2.0 * v - 1.0);

            // Subtle oblateness (real Saturn is flattened at the poles!)
            double bandWave = 0.5 + 0.5 * Math.Sin(phi * 11.0);
            double r = 0.58 + 0.012 * Math.Sin(theta * 3.0 + phi * 5.0);

            double x = r * Math.Sin(phi) * Math.Cos(theta);
            double y = r * Math.Cos(phi) * 0.90;
            double z = r * Math.Sin(phi) * Math.Sin(theta);

            // Slight bright atmospheric edge + distinct cloud bands
            double bandTone = 0.25 + 0.45 * bandWave + 0.25 * Math.Pow(Math.Sin(phi), 2.0);
            // Darken narrow equator band slightly so rings pop sharply
            if (Math.Abs(Math.Cos(phi)) < 0.08) bandTone *= 0.65;

            _saturnPoints.Add(new Point3D
            {
                X = x, Y = y, Z = z,
                Tone = Math.Clamp(bandTone, 0.12, 1.0),
                BaseSize = 0.9 + bandWave * 0.65,
                IsRing = false
            });
        }

        // 2. Realistic multi-ring system with Cassini Division & Encke Gap!
        for (int i = 0; i < 2250; i++)
        {
            double roll = rng.NextDouble();
            double dist;
            double tone;
            double size;

            if (roll < 0.10)
            {
                // C-Ring (inner faint dust ring)
                dist = 0.72 + rng.NextDouble() * 0.16;
                tone = 0.20 + rng.NextDouble() * 0.22;
                size = 0.75;
            }
            else if (roll < 0.58)
            {
                // B-Ring (brightest, densest main ring)
                dist = 0.89 + rng.NextDouble() * 0.30;
                double ripple = 0.5 + 0.5 * Math.Sin((dist - 0.89) * 58.0);
                tone = 0.62 + 0.36 * ripple;
                size = 1.0 + ripple * 0.55;
            }
            else if (roll < 0.94)
            {
                // A-Ring (outside Cassini Division 1.19–1.26)
                dist = 1.26 + rng.NextDouble() * 0.29;
                // Encke Gap around 1.48–1.50
                if (dist > 1.47 && dist < 1.50) dist += 0.04;
                double ripple = 0.5 + 0.5 * Math.Sin((dist - 1.26) * 44.0);
                tone = 0.42 + 0.40 * ripple;
                size = 0.85 + ripple * 0.45;
            }
            else
            {
                // F-Ring (thin crisp outer icy halo ring)
                dist = 1.59 + (rng.NextDouble() - 0.5) * 0.025;
                tone = 0.88 + rng.NextDouble() * 0.12;
                size = 1.1;
            }

            double angle = rng.NextDouble() * Math.PI * 2.0;
            double thickness = (rng.NextDouble() - 0.5) * 0.018;

            double rx = Math.Cos(angle) * dist;
            double ry = thickness;
            double rz = Math.Sin(angle) * dist;

            // Classic heroic Saturn tilt: ~23° X and ~-22° Z
            double tiltX = 0.40;
            double y1 = ry * Math.Cos(tiltX) - rz * Math.Sin(tiltX);
            double z1 = ry * Math.Sin(tiltX) + rz * Math.Cos(tiltX);
            double tiltZ = -0.37;
            double x2 = rx * Math.Cos(tiltZ) - y1 * Math.Sin(tiltZ);
            double y2 = rx * Math.Sin(tiltZ) + y1 * Math.Cos(tiltZ);

            _saturnPoints.Add(new Point3D
            {
                X = x2, Y = y2, Z = z1,
                Tone = Math.Clamp(tone, 0.15, 1.0),
                BaseSize = size,
                IsRing = true
            });
        }
    }

    private void GenerateStars(Random rng)
    {
        for (int i = 0; i < 150; i++)
        {
            _stars.Add(new Star
            {
                X = rng.NextDouble(),
                Y = rng.NextDouble(),
                Size = 0.55 + rng.NextDouble() * 1.55,
                Phase = rng.NextDouble() * Math.PI * 2.0,
                Speed = 0.0018 + rng.NextDouble() * 0.005
            });
        }
    }

    private void Start()
    {
        if (_running) return;
        _running = true;
        CompositionTarget.Rendering += OnRender;
    }

    private void Stop()
    {
        if (!_running) return;
        _running = false;
        _lastRenderTime = TimeSpan.MinValue;
        CompositionTarget.Rendering -= OnRender;
    }

    private void OnRender(object? sender, EventArgs e)
    {
        if (!IsVisible || !IsAnimationEnabled || Scene == 3) return;

        // Cap the decorative scene at ~30 FPS. The launcher UI remains responsive
        // while the planet keeps a smooth, low-cost idle animation.
        if (e is RenderingEventArgs renderingArgs)
        {
            if (_lastRenderTime != TimeSpan.MinValue &&
                renderingArgs.RenderingTime - _lastRenderTime < TimeSpan.FromMilliseconds(33))
                return;
            _lastRenderTime = renderingArgs.RenderingTime;
        }

        if (IsAnimationEnabled)
            _angle += 0.0062 * Speed;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 10 || h <= 10) return;

        Brush[] palette = _isMonochromeTheme ? _darkPalette : _bluePalette;
        Brush starBrush = _isMonochromeTheme ? _starBrushWhite : _starBrushBlue;

        // Ambient twinkling starfield
        for (int i = 0; i < Stars; i++)
        {
            var s = _stars[i];
            double sx = ((s.X + _angle * s.Speed * 3.0) % 1.0) * w;
            double sy = s.Y * h;
            double twinkle = 0.65 + 0.35 * Math.Sin(_angle * 5.0 + s.Phase);
            double r = s.Size * twinkle;
            dc.DrawEllipse(starBrush, null, new Point(sx, sy), r, r);
        }

        if (Scene >= 2) return;
        // Hero Saturn centered on the right half
        double cx = w * 0.70;
        double cy = h * 0.50;
        double scale = Math.Min(w, h) * 0.38 * PlanetScale;

        // Soft glowing nebula / atmospheric aura behind Saturn
        var glowBrush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        if (_isMonochromeTheme)
        {
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(40, 220, 226, 236), 0.0));
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(14, 120, 126, 138), 0.50));
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 10, 10, 12), 1.0));
        }
        else
        {
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(62, accent.R, accent.G, accent.B), 0.0));
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(24, accent.R, accent.G, accent.B), 0.48));
            glowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 4, 10, 20), 1.0));
        }
        dc.DrawEllipse(glowBrush, null, new Point(cx, cy), scale * 1.55, scale * 1.32);

        double cosY = Math.Cos(_angle);
        double sinY = Math.Sin(_angle);

        // Precompute gentle lighting direction (top-right rim light)
        const double lx = 0.58;
        const double ly = -0.38;
        const double lz = -0.72;

        for (int i = 0; i < _saturnPoints.Count; i++)
        {
            var p = _saturnPoints[i];
            if (Scene == 1 && p.IsRing) continue;

            // Rotate smoothly around Y axis
            double rx = p.X * cosY + p.Z * sinY;
            double rz = -p.X * sinY + p.Z * cosY;
            double ry = p.Y;

            // Perspective projection
            double perspective = 3.0 / (3.0 + rz + 0.55);
            double sx = cx + rx * scale * perspective;
            double sy = cy + ry * scale * perspective;

            double light;
            if (!p.IsRing)
            {
                // Occlude back half slightly for crisp 3D solid planet illusion
                double len = Math.Sqrt(rx * rx + ry * ry + rz * rz) + 1e-6;
                double nx = rx / len;
                double ny = ry / len;
                double nz = rz / len;
                double diff = Math.Max(0.0, nx * lx + ny * ly + nz * lz);
                // Fresnel rim highlight makes the planet silhouette pop!
                double rim = Math.Pow(1.0 - Math.Clamp(-nz, 0.0, 1.0), 2.4);
                light = 0.22 + 0.52 * diff + 0.58 * rim;
                // Slightly dim far side behind center
                if (rz > 0.28) light *= 0.45;
            }
            else
            {
                double depthNorm = Math.Clamp((1.55 - rz) / 3.1, 0.0, 1.0);
                light = 0.35 + 0.65 * depthNorm;
            }

            double finalTone = Math.Clamp(p.Tone * light, 0.0, 1.0);
            int brushIdx = Math.Clamp((int)(finalTone * (palette.Length - 1)), 0, palette.Length - 1);
            double dot = p.BaseSize * perspective * 1.15;

            dc.DrawRectangle(palette[brushIdx], null, new Rect(sx - dot * 0.5, sy - dot * 0.5, dot, dot));
        }
    }
}
