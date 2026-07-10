using System.Windows.Media;
using Microsoft.Win32;

namespace Jnob;

/// <summary>A resolved set of colors for the OSD.</summary>
public sealed class Palette
{
    public bool IsDark;
    public Brush PanelBg = Brushes.Black;
    public Brush Text = Brushes.White;
    public Brush Track = Brushes.Gray;
    public Brush Accent = Brushes.DodgerBlue;
    public Brush IconBg = Brushes.Gray;
}

/// <summary>
/// Picks light/dark colors. "Auto" reads the Windows setting
/// (Settings &gt; Personalization &gt; Colors &gt; "Choose your mode").
/// </summary>
public static class ThemeManager
{
    public static string Mode { get; set; } = "Auto"; // Auto | Light | Dark

    public static bool IsDark() => Mode switch
    {
        "Light" => false,
        "Dark" => true,
        _ => SystemUsesDark()
    };

    private static bool SystemUsesDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (k?.GetValue("AppsUseLightTheme") is int i) return i == 0;
        }
        catch { }
        return true; // sensible default
    }

    public static Palette Current() => IsDark() ? Dark : Light;

    private static readonly Palette Dark = new()
    {
        IsDark = true,
        PanelBg = Frozen(Color.FromArgb(0xF0, 0x2C, 0x2C, 0x2C)),
        Text = Frozen(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF)),
        Track = Frozen(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
        Accent = Frozen(Color.FromArgb(0xFF, 0x60, 0xCD, 0xFF)),
        IconBg = Frozen(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)),
    };

    private static readonly Palette Light = new()
    {
        IsDark = false,
        PanelBg = Frozen(Color.FromArgb(0xF2, 0xF9, 0xF9, 0xF9)),
        Text = Frozen(Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A)),
        Track = Frozen(Color.FromArgb(0x24, 0x00, 0x00, 0x00)),
        Accent = Frozen(Color.FromArgb(0xFF, 0x00, 0x5F, 0xB8)),
        IconBg = Frozen(Color.FromArgb(0x14, 0x00, 0x00, 0x00)),
    };

    private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
}
