using System.Threading;
using System.Windows;

namespace Jnob;

internal static class Program
{
    private static Mutex? _mutex;

    [STAThread]
    private static void Main()
    {
        // Single instance: two copies would fight over the keyboard hook.
        _mutex = new Mutex(true, "Jnob_SingleInstance_2F1A", out bool created);
        if (!created) return;

        Log.Write("=== Jnob starting ===");

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        var config = Config.Load();
        Strings.Set(config.Language);
        ThemeManager.Mode = config.Theme;

        var audio = new AudioController();
        var osd = new Osd();
        var controller = new KnobController(audio, osd, config);

        var hook = new KeyboardHook
        {
            VkUp = config.VkUp,
            VkDown = config.VkDown,
            VkPress = config.VkPress
        };
        hook.Knob += controller.OnKnob;
        try { hook.Install(); }
        catch (Exception ex) { Log.Write("Hook install failed: " + ex.Message); }

        TrayIcon? tray = null;
        tray = new TrayIcon(audio, controller, config, () =>
        {
            hook.Dispose();
            tray?.Dispose();
            app.Shutdown();
        });

        app.Run();

        hook.Dispose();
        audio.Dispose();
        try { _mutex.ReleaseMutex(); } catch { }
        Log.Write("=== Jnob stopped ===");
    }
}
