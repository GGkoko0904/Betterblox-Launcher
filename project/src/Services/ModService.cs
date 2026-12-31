using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using BetterBlox.Models;

namespace BetterBlox.Services;

public static class ModService
{
    internal static readonly string[] CursorFileNames =
    {
        "ArrowCursor.png",
        "ArrowFarCursor.png",
        "IBeamCursor.png"
    };

    private static string BackupDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BetterBlox",
        "Backups",
        "Cursors");

    public static (bool Success, string Message) ApplyCursorPreset(LauncherSettings settings)
    {
        var exes = RobloxService.FindAllOfficialPlayerExecutables(settings.CustomRobloxPath);
        if (exes.Count == 0)
            return (false, "Roblox Player not found.");

        int patchedFolders = 0;

        foreach (string exe in exes)
        {
            string? versionDir = Path.GetDirectoryName(exe);
            if (versionDir is null) continue;

            string cursorDir = Path.Combine(versionDir, "content", "textures", "Cursors", "KeyboardMouse");
            if (!Directory.Exists(cursorDir))
            {
                try { Directory.CreateDirectory(cursorDir); } catch { continue; }
            }

            try
            {
                // Always save original Roblox cursors ONCE before modifying them
                BackupOriginalsIfNeeded(cursorDir);

                int targetSize = WindowsPointerSize();

                if (settings.CursorSet == "Roblox original")
                {
                    RestoreOriginals(cursorDir);
                }
                else if (settings.CursorSet == "Custom" &&
                         !string.IsNullOrWhiteSpace(settings.CustomCursorPath) &&
                         File.Exists(settings.CustomCursorPath))
                {
                    using var customBmp = LoadAndResizeCursor(settings.CustomCursorPath, targetSize);
                    customBmp.Save(Path.Combine(cursorDir, "ArrowCursor.png"), ImageFormat.Png);
                    customBmp.Save(Path.Combine(cursorDir, "ArrowFarCursor.png"), ImageFormat.Png);
                    using var ibeam = RenderIBeam(settings.DarkCursorEnabled, blueAccent: false, targetSize);
                    ibeam.Save(Path.Combine(cursorDir, "IBeamCursor.png"), ImageFormat.Png);
                }
                else
                {
                    using var arrow = RenderArrowCursor(settings.CursorSet, settings.DarkCursorEnabled, targetSize);
                    using var arrowFar = RenderArrowCursor(settings.CursorSet, settings.DarkCursorEnabled, targetSize, far: true);
                    using var ibeam = RenderIBeam(settings.DarkCursorEnabled,
                        blueAccent: settings.CursorSet.Contains("Blue and white", StringComparison.OrdinalIgnoreCase),
                        targetSize);

                    arrow.Save(Path.Combine(cursorDir, "ArrowCursor.png"), ImageFormat.Png);
                    arrowFar.Save(Path.Combine(cursorDir, "ArrowFarCursor.png"), ImageFormat.Png);
                    ibeam.Save(Path.Combine(cursorDir, "IBeamCursor.png"), ImageFormat.Png);
                }

                patchedFolders++;
            }
            catch { }
        }

        if (patchedFolders == 0)
            return (false, "Could not write cursor files to the Roblox folder.");

        string label = settings.DarkCursorEnabled && settings.CursorSet == "Windows"
            ? "Dark"
            : settings.CursorSet;
        return (true, $"Applied {label} to {patchedFolders} Roblox folders.");
    }

    public static (bool Success, string Message) RestoreDefaultCursors(LauncherSettings settings)
    {
        var exes = RobloxService.FindAllOfficialPlayerExecutables(settings.CustomRobloxPath);
        int restored = 0;
        foreach (string exe in exes)
        {
            string? versionDir = Path.GetDirectoryName(exe);
            if (versionDir is null) continue;
            string cursorDir = Path.Combine(versionDir, "content", "textures", "Cursors", "KeyboardMouse");
            if (Directory.Exists(cursorDir) && RestoreOriginals(cursorDir))
                restored++;
        }
        return restored > 0
            ? (true, $"Restored original cursors in {restored} folders.")
            : (false, "No cursor backup available yet.");
    }

    public static byte[] RenderPreviewPngBytes(string preset, bool dark, string? customPath = null)
    {
        int size = WindowsPointerSize();
        using var bmp = (preset == "Custom" && !string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
            ? LoadAndResizeCursor(customPath, size)
            : RenderArrowCursor(preset, dark, size);

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    private static void BackupOriginalsIfNeeded(string cursorDir)
    {
        Directory.CreateDirectory(BackupDir);
        foreach (string file in CursorFileNames)
        {
            string src = Path.Combine(cursorDir, file);
            string bak = Path.Combine(BackupDir, file);
            if (File.Exists(src) && !File.Exists(bak))
            {
                try { File.Copy(src, bak, overwrite: false); } catch { }
            }
        }
    }

    private static bool RestoreOriginals(string cursorDir)
    {
        bool any = false;
        foreach (string file in CursorFileNames)
        {
            string bak = Path.Combine(BackupDir, file);
            string dst = Path.Combine(cursorDir, file);
            if (File.Exists(bak))
            {
                try
                {
                    File.Copy(bak, dst, overwrite: true);
                    any = true;
                }
                catch { }
            }
        }
        return any;
    }

    private static int WindowsPointerSize()
    {
        int pixels = System.Windows.Forms.SystemInformation.CursorSize.Width;
        try
        {
            // Accessibility pointer scaling can exceed the standard DPI-based cursor metric.
            if (Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Cursors", "CursorBaseSize", null) is int logical && logical > 0)
                pixels = (int)Math.Round(logical * pixels / 32d);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        return Math.Clamp(pixels, 16, 512);
    }

    private static Bitmap LoadAndResizeCursor(string path, int size)
    {
        using var src = new Bitmap(path);
        var bmp = new Bitmap(size * 2, size * 2, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        // Roblox centers the texture on the pointer. Keep the arrow in its lower right quadrant.
        int left = src.Width, top = src.Height, right = -1, bottom = -1;
        for (int y = 0; y < src.Height; y++)
        for (int x = 0; x < src.Width; x++)
        {
            if (src.GetPixel(x, y).A < 16) continue;
            left = Math.Min(x, left);
            top = Math.Min(y, top);
            right = Math.Max(x, right);
            bottom = Math.Max(y, bottom);
        }
        if (right >= left)
        {
            var bounds = Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
            float scale = size / (float)Math.Max(src.Width, src.Height);
            g.DrawImage(src, new RectangleF(size, size, bounds.Width * scale, bounds.Height * scale),
                bounds, GraphicsUnit.Pixel);
        }
        return bmp;
    }

    private static Bitmap RenderArrowCursor(string preset, bool dark, int size, bool far = false)
    {
        float s = size / 64f;
        var bmp = new Bitmap(size * 2, size * 2, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        g.TranslateTransform(size / 2f, size / 2f);
        if (preset == "Dot (Crosshair)")
        {
            Color fill = dark ? Color.FromArgb(245, 22, 26, 36) : Color.FromArgb(255, 255, 255, 255);
            Color ring = dark ? Color.FromArgb(255, 96, 192, 255) : Color.FromArgb(255, 20, 120, 255);
            using var pen = new Pen(ring, 3.2f * s);
            using var brush = new SolidBrush(fill);
            g.DrawEllipse(pen, 22 * s, 22 * s, 20 * s, 20 * s);
            g.FillEllipse(brush, 28 * s, 28 * s, 8 * s, 8 * s);
            g.DrawLine(pen, 32 * s, 12 * s, 32 * s, 20 * s);
            g.DrawLine(pen, 32 * s, 44 * s, 32 * s, 52 * s);
            g.DrawLine(pen, 12 * s, 32 * s, 20 * s, 32 * s);
            g.DrawLine(pen, 44 * s, 32 * s, 52 * s, 32 * s);
            return bmp;
        }

        PointF[] basePoints = preset switch
        {
            "Classic (2006)" => new[]
            {
                new PointF(8, 6), new PointF(8, 48), new PointF(20, 37),
                new PointF(28, 55), new PointF(35, 52), new PointF(27, 34),
                new PointF(43, 34)
            },
            "Classic (2013)" => new[]
            {
                new PointF(10, 6), new PointF(10, 49), new PointF(21, 39),
                new PointF(30, 56), new PointF(36, 53), new PointF(28, 36),
                new PointF(44, 35)
            },
            _ => new[]
            {
                new PointF(10, 6), new PointF(10, 50), new PointF(22, 39),
                new PointF(31, 56), new PointF(37, 52), new PointF(29, 36),
                new PointF(46, 35)
            }
        };
        // Place the first vertex on the center pixel for every arrow preset.
        g.TranslateTransform((32f - basePoints[0].X) * s, (32f - basePoints[0].Y) * s);
        g.TranslateTransform(.5f, .5f);
        PointF[] arrowPoints = Array.ConvertAll(basePoints, pt => new PointF(pt.X * s, pt.Y * s));

        Brush fillBrush;
        Color outlineColor;
        float outlineWidth = 3.2f * s;

        if (preset == "Blue and white (BetterBlox)")
        {
            fillBrush = new LinearGradientBrush(
                new PointF(8 * s, 6 * s), new PointF(46 * s, 54 * s),
                dark ? Color.FromArgb(255, 22, 92, 215) : Color.FromArgb(255, 255, 255, 255),
                dark ? Color.FromArgb(255, 10, 22, 48) : Color.FromArgb(255, 56, 178, 255));
            outlineColor = dark ? Color.FromArgb(255, 125, 218, 255) : Color.FromArgb(255, 12, 52, 130);
        }
        else if (dark)
        {
            fillBrush = new SolidBrush(Color.FromArgb(255, 18, 20, 26));
            outlineColor = Color.FromArgb(255, 235, 242, 255);
        }
        else
        {
            fillBrush = new SolidBrush(far ? Color.FromArgb(245, 225, 242, 255) : Color.White);
            outlineColor = Color.FromArgb(255, 15, 18, 24);
        }

        using (var shadowPath = new GraphicsPath())
        {
            var shifted = Array.ConvertAll(arrowPoints, pt => new PointF(pt.X + 2.5f * s, pt.Y + 3f * s));
            shadowPath.AddPolygon(shifted);
            using var shadowBrush = new SolidColorBrushFallback(Color.FromArgb(75, 0, 0, 0)).Brush;
            g.FillPath(shadowBrush, shadowPath);
        }

        using (fillBrush)
        using (var pen = new Pen(outlineColor, outlineWidth) { LineJoin = LineJoin.Round })
        {
            g.FillPolygon(fillBrush, arrowPoints);
            g.DrawPolygon(pen, arrowPoints);
        }

        return bmp;
    }

    private static Bitmap RenderIBeam(bool dark, bool blueAccent, int size)
    {
        float s = size / 64f;
        var bmp = new Bitmap(size * 2, size * 2, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        g.TranslateTransform(size / 2f, size / 2f);
        Color inner = blueAccent ? Color.FromArgb(255, 92, 198, 255) : (dark ? Color.FromArgb(255, 24, 26, 34) : Color.White);
        Color border = dark ? Color.White : Color.FromArgb(255, 15, 20, 30);

        using var outerPen = new Pen(border, 6.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var innerPen = new Pen(inner, 2.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        DrawIBeamLines(g, outerPen, s);
        DrawIBeamLines(g, innerPen, s);
        return bmp;
    }

    private static void DrawIBeamLines(Graphics g, Pen pen, float s)
    {
        g.DrawLine(pen, 24 * s, 14 * s, 40 * s, 14 * s);
        g.DrawLine(pen, 32 * s, 14 * s, 32 * s, 50 * s);
        g.DrawLine(pen, 24 * s, 50 * s, 40 * s, 50 * s);
    }

    private readonly struct SolidColorBrushFallback
    {
        public readonly SolidBrush Brush;
        public SolidColorBrushFallback(Color c) => Brush = new SolidBrush(c);
    }
}
