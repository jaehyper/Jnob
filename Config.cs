using System.IO;
using System.Text.Json;

namespace Jnob;

/// <summary>User settings, stored as JSON in %AppData%\Jnob\config.json.</summary>
public sealed class Config
{
    // Virtual key codes the knob sends. Defaults match the AK820 Max out of the box.
    public int VkUp { get; set; } = Native.VK_VOLUME_UP;     // 0xAF turn clockwise
    public int VkDown { get; set; } = Native.VK_VOLUME_DOWN; // 0xAE turn counter-clockwise
    public int VkPress { get; set; } = Native.VK_VOLUME_MUTE;// 0xAD press the knob

    /// <summary>How much each rotation step changes the volume (percent).</summary>
    public double StepPercent { get; set; } = 2.0;

    /// <summary>Seconds of no knob activity before the target resets back to Master. 0 = never reset.</summary>
    public double ResetToMasterSeconds { get; set; } = 4.0;

    /// <summary>UI language: Auto (follow Windows) | TH | EN.</summary>
    public string Language { get; set; } = "Auto";

    /// <summary>Pop-up theme: Auto (follow Windows) | Light | Dark.</summary>
    public string Theme { get; set; } = "Auto";

    /// <summary>Remember the last target the knob controlled.</summary>
    public string LastTargetKind { get; set; } = "Master";
    public string LastTargetKey { get; set; } = "MASTER";

    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jnob");
    private static string FilePath => Path.Combine(Dir, "config.json");

    public static Config Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var cfg = JsonSerializer.Deserialize<Config>(File.ReadAllText(FilePath));
                if (cfg != null) return cfg;
            }
        }
        catch (Exception ex) { Log.Write("Config.Load: " + ex.Message); }
        return new Config();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Log.Write("Config.Save: " + ex.Message); }
    }
}
