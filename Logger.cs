using System.IO;

namespace Jnob;

/// <summary>Tiny append-only logger to %AppData%\Jnob\log.txt for troubleshooting.</summary>
internal static class Log
{
    private static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Jnob", "log.txt");

    public static void Write(string msg)
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(Path);
            if (dir != null) Directory.CreateDirectory(dir);
            File.AppendAllText(Path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {msg}{Environment.NewLine}");
        }
        catch { /* logging must never crash the app */ }
    }
}
