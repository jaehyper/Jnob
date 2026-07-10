using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Jnob;

/// <summary>System-tray icon: pick the target, switch language/theme, autostart, quit.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly WF.NotifyIcon _icon;
    private readonly WF.ContextMenuStrip _menu;
    private readonly AudioController _audio;
    private readonly KnobController _controller;
    private readonly Config _config;
    private readonly Action _onExit;

    public TrayIcon(AudioController audio, KnobController controller, Config config, Action onExit)
    {
        _audio = audio;
        _controller = controller;
        _config = config;
        _onExit = onExit;

        _menu = new WF.ContextMenuStrip();
        _menu.Opening += (_, _) => BuildMenu(); // rebuild every time (fresh app list + current language)

        _icon = new WF.NotifyIcon
        {
            Icon = MakeIcon(),
            Visible = true,
            Text = "Jnob",
            ContextMenuStrip = _menu
        };

        BuildMenu();
    }

    private void BuildMenu()
    {
        _menu.Items.Clear();

        _menu.Items.Add(new WF.ToolStripMenuItem(Strings.PickHeader) { Enabled = false });
        _menu.Items.Add(new WF.ToolStripSeparator());

        foreach (var t in _audio.GetTargets())
        {
            var captured = t;
            var item = new WF.ToolStripMenuItem(t.DisplayName)
            {
                Checked = t.Kind.ToString() == _controller.CurrentKind && t.Key == _controller.CurrentKey
            };
            item.Click += (_, _) => _controller.SetTarget(captured);
            _menu.Items.Add(item);
        }

        _menu.Items.Add(new WF.ToolStripSeparator());

        // Language submenu
        var lang = new WF.ToolStripMenuItem(Strings.LanguageMenu);
        lang.DropDownItems.Add(Choice(Strings.LangAuto, "Auto", _config.Language, SetLanguage));
        lang.DropDownItems.Add(Choice("ไทย", "TH", _config.Language, SetLanguage));
        lang.DropDownItems.Add(Choice("English", "EN", _config.Language, SetLanguage));
        _menu.Items.Add(lang);

        // Theme submenu
        var theme = new WF.ToolStripMenuItem(Strings.ThemeMenu);
        theme.DropDownItems.Add(Choice(Strings.ThemeAuto, "Auto", _config.Theme, SetTheme));
        theme.DropDownItems.Add(Choice(Strings.ThemeLight, "Light", _config.Theme, SetTheme));
        theme.DropDownItems.Add(Choice(Strings.ThemeDark, "Dark", _config.Theme, SetTheme));
        _menu.Items.Add(theme);

        _menu.Items.Add(new WF.ToolStripSeparator());

        var auto = new WF.ToolStripMenuItem(Strings.Autostart) { Checked = AutoStart.IsEnabled() };
        auto.Click += (_, _) => AutoStart.Set(!AutoStart.IsEnabled());
        _menu.Items.Add(auto);

        var exit = new WF.ToolStripMenuItem(Strings.Exit);
        exit.Click += (_, _) => _onExit();
        _menu.Items.Add(exit);
    }

    private static WF.ToolStripMenuItem Choice(string label, string value, string current, Action<string> onPick)
    {
        var it = new WF.ToolStripMenuItem(label) { Checked = current == value };
        it.Click += (_, _) => onPick(value);
        return it;
    }

    private void SetLanguage(string v)
    {
        _config.Language = v;
        _config.Save();
        Strings.Set(v);
        _controller.Preview();
    }

    private void SetTheme(string v)
    {
        _config.Theme = v;
        _config.Save();
        ThemeManager.Mode = v;
        _controller.Preview();
    }

    /// <summary>Draw the Jnob knob (silver cylinder) at runtime so no .ico asset is needed.</summary>
    private static SD.Icon MakeIcon()
    {
        using var bmp = new SD.Bitmap(32, 32);
        using (var g = SD.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(SD.Color.Transparent);

            using var wall = new SD.SolidBrush(SD.Color.FromArgb(0xA0, 0xA6, 0xAD));
            using var baseDark = new SD.SolidBrush(SD.Color.FromArgb(0x86, 0x8C, 0x93));
            using var face = new SD.SolidBrush(SD.Color.FromArgb(0xEC, 0xEE, 0xF1));
            using var dot = new SD.SolidBrush(SD.Color.FromArgb(0x6E, 0x74, 0x7C));
            using var rim = new SD.Pen(SD.Color.FromArgb(0xC4, 0xC9, 0xCF));

            g.FillRectangle(wall, 3, 11, 26, 11);   // cylinder body
            g.FillEllipse(baseDark, 3, 16, 26, 11); // rounded base
            g.FillEllipse(face, 3, 5, 26, 13);      // top face
            g.DrawEllipse(rim, 3, 5, 26, 13);
            g.FillRectangle(dot, 15, 7, 2, 6);      // position indicator
        }
        return SD.Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}
