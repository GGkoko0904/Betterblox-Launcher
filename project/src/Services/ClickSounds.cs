using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Text;

namespace BetterBlox.Services;

internal enum ClickCue { Tap, Navigate, Enable, Disable, Launch }

internal sealed class ClickSounds : IDisposable
{
    private readonly Dictionary<ClickCue, SoundPlayer> players = new();
    private int style, volume;

    public void Play(int sound, int level, ClickCue cue)
    {
        if (style != sound || volume != level)
        {
            Dispose();
            style = sound;
            volume = level;
        }
        if (sound is < 1 or > 3 || level <= 0) return;

        try
        {
            if (!players.TryGetValue(cue, out var player))
            {
                player = new SoundPlayer(new MemoryStream(Render(sound, level, cue), false));
                players.Add(cue, player);
                player.Load();
            }
            player.Play();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            // A missing audio device must never interrupt the button's action.
            Dispose();
        }
    }

    internal static byte[] Render(int style, int level, ClickCue cue)
    {
        const int rate = 44100;
        var (pitch, length) = cue switch
        {
            ClickCue.Navigate => (0.82, 0.116),
            ClickCue.Enable => (1.19, 0.125),
            ClickCue.Disable => (0.91, 0.104),
            ClickCue.Launch => (0.72, 0.235),
            _ => (1.0, 0.082)
        };
        int samples = (int)(rate * length);
        using var buffer = new MemoryStream(44 + samples * 2);
        using var writer = new BinaryWriter(buffer, Encoding.ASCII, true);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(samples * 2);

        double gain = Math.Clamp(level, 0, 100) * 198.0;
        double phase = 0;
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)rate, u = i / (samples - 1.0);
            double bend = 1 - Math.Exp(-5 * u);
            if (cue == ClickCue.Disable) bend = 1 - bend;
            if (cue == ClickCue.Launch) bend = 1.6 * Math.Sqrt(u);
            double hz = style switch
            {
                2 => 1100 + 145 * bend,
                3 => 400 + 95 * Math.Floor(bend * 5),
                _ => 425 + 480 * bend
            };
            phase += Math.Tau * hz * pitch / rate;
            double wave = style switch
            {
                2 => 0.63 * Math.Sin(phase) + Math.Exp(-6 * u) *
                     (0.24 * Math.Sin(phase * 2.71) + 0.13 * Math.Sin(phase * 4.12)),
                3 => 0.75 * Math.Sin(phase) + 0.18 * Math.Sin(3 * phase) + 0.07 * Math.Sin(5 * phase),
                _ => 0.87 * Math.Sin(phase) + 0.13 * Math.Sin(2 * phase)
            };
            double envelope = Math.Min(1, t / 0.002) * Math.Exp(-3.9 * u) * Math.Min(1, (1 - u) * 10);
            writer.Write((short)(gain * envelope * wave));
        }
        return buffer.ToArray();
    }

    public void Dispose()
    {
        foreach (var player in players.Values)
        {
            player.Stream?.Dispose();
            player.Dispose();
        }
        players.Clear();
    }
}
