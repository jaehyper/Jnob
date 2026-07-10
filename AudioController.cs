using System.Diagnostics;
using System.Windows;               // Int32Rect
using System.Windows.Media;         // ImageSource
using System.Windows.Media.Imaging; // BitmapSizeOptions
using NAudio.CoreAudioApi;

namespace Jnob;

public enum TargetKind { Master, App }

/// <summary>One thing the knob can control: either the system master, or a specific app.</summary>
public sealed class AudioTarget
{
    public TargetKind Kind;
    public string Key = "";        // "MASTER" or the lower-cased process name
    public string DisplayName = "";
    public ImageSource? Icon;
    public float Volume;           // 0..1, captured when the target was listed
    public bool Mute;
}

/// <summary>
/// Wraps the Windows Core Audio (WASAPI) session API via NAudio to read/set per-app volume,
/// exactly like the Windows Volume Mixer does.
/// </summary>
public sealed class AudioController : IDisposable
{
    private readonly MMDeviceEnumerator _enum = new();

    /// <summary>Master + one entry per app currently holding an audio session.</summary>
    public List<AudioTarget> GetTargets()
    {
        var list = new List<AudioTarget>();
        try
        {
            using var device = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            list.Add(new AudioTarget
            {
                Kind = TargetKind.Master,
                Key = "MASTER",
                DisplayName = Strings.MasterName,
                Icon = null,
                Volume = device.AudioEndpointVolume.MasterVolumeLevelScalar,
                Mute = device.AudioEndpointVolume.Mute
            });

            var sessions = device.AudioSessionManager.Sessions;
            int own = Environment.ProcessId;
            var seen = new HashSet<string>();

            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                uint pid = s.GetProcessID;
                if (pid == 0 || (int)pid == own) continue;

                string name;
                string? path = null;
                try
                {
                    var p = Process.GetProcessById((int)pid);
                    name = p.ProcessName;
                    try { path = p.MainModule?.FileName; } catch { /* elevated / access denied */ }
                }
                catch { continue; }

                string key = name.ToLowerInvariant();
                if (!seen.Add(key)) continue; // collapse multiple sessions of one process into one entry

                list.Add(new AudioTarget
                {
                    Kind = TargetKind.App,
                    Key = key,
                    DisplayName = Pretty(name, s.DisplayName),
                    Icon = LoadIcon(path),
                    Volume = s.SimpleAudioVolume.Volume,
                    Mute = s.SimpleAudioVolume.Mute
                });
            }
        }
        catch (Exception ex) { Log.Write("GetTargets: " + ex.Message); }
        return list;
    }

    public bool TryGetState(AudioTarget t, out float vol, out bool mute)
    {
        vol = 0; mute = false;
        try
        {
            using var device = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            if (t.Kind == TargetKind.Master)
            {
                vol = device.AudioEndpointVolume.MasterVolumeLevelScalar;
                mute = device.AudioEndpointVolume.Mute;
                return true;
            }
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (ProcName(s.GetProcessID) == t.Key)
                {
                    vol = s.SimpleAudioVolume.Volume;
                    mute = s.SimpleAudioVolume.Mute;
                    return true;
                }
            }
        }
        catch (Exception ex) { Log.Write("TryGetState: " + ex.Message); }
        return false;
    }

    public void SetVolume(AudioTarget t, float vol)
    {
        vol = Math.Clamp(vol, 0f, 1f);
        try
        {
            using var device = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            if (t.Kind == TargetKind.Master)
            {
                device.AudioEndpointVolume.MasterVolumeLevelScalar = vol;
                return;
            }
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (ProcName(s.GetProcessID) == t.Key)
                {
                    var sv = s.SimpleAudioVolume;
                    sv.Volume = vol;
                    sv.Mute = false; // turning the knob also unmutes, which is what people expect
                }
            }
        }
        catch (Exception ex) { Log.Write("SetVolume: " + ex.Message); }
    }

    public void SetMute(AudioTarget t, bool mute)
    {
        try
        {
            using var device = _enum.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            if (t.Kind == TargetKind.Master)
            {
                device.AudioEndpointVolume.Mute = mute;
                return;
            }
            var sessions = device.AudioSessionManager.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (ProcName(s.GetProcessID) == t.Key)
                    s.SimpleAudioVolume.Mute = mute;
            }
        }
        catch (Exception ex) { Log.Write("SetMute: " + ex.Message); }
    }

    private static string? ProcName(uint pid)
    {
        try { return Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); }
        catch { return null; }
    }

    private static string Pretty(string proc, string? display)
    {
        if (!string.IsNullOrWhiteSpace(display) && !display.StartsWith("@") && display.Length <= 40)
            return display!;
        if (proc.Length == 0) return proc;
        return char.ToUpperInvariant(proc[0]) + proc.Substring(1);
    }

    private static ImageSource? LoadIcon(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (ico == null) return null;
            var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        catch { return null; }
    }

    public void Dispose() => _enum.Dispose();
}
