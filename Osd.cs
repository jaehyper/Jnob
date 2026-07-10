using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WHAlign = System.Windows.HorizontalAlignment;
using WVAlign = System.Windows.VerticalAlignment;

namespace Jnob;

/// <summary>
/// The on-screen pop-up: a borderless, click-through, non-activating panel styled after the
/// Windows 11 volume flyout (rounded, soft shadow, Segoe UI Variable, system accent).
/// Colors come from <see cref="ThemeManager"/> and are re-applied on every show, so a
/// theme switch takes effect the next time the pop-up appears.
/// </summary>
public sealed class Osd : Window
{
    private const double ColW = 236;   // fixed text/bar column width -> panel width never jumps

    private readonly Border _panel = new();
    private readonly Border _iconBox = new();
    private readonly Image _icon = new();
    private readonly TextBlock _glyph = new();
    private readonly TextBlock _name = new();
    private readonly TextBlock _percent = new();
    private readonly TextBlock _header = new();
    private readonly Border _track = new();
    private readonly Border _fill = new();
    private readonly DropShadowEffect _shadow = new() { BlurRadius = 26, ShadowDepth = 0, Color = Colors.Black };
    private readonly DispatcherTimer _hideTimer;

    public Osd()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        Focusable = false;
        IsHitTestVisible = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Opacity = 0;

        // Windows 11 system font, with graceful fallback on Windows 10.
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");

        // --- icon (falls back to a speaker glyph when an app has no icon) ---
        _icon.Width = 30; _icon.Height = 30;
        _icon.HorizontalAlignment = WHAlign.Center; _icon.VerticalAlignment = WVAlign.Center;

        _glyph.Text = "\U0001F50A"; _glyph.FontSize = 22;
        _glyph.HorizontalAlignment = WHAlign.Center; _glyph.VerticalAlignment = WVAlign.Center;
        _glyph.Visibility = Visibility.Collapsed;

        var iconInner = new Grid();
        iconInner.Children.Add(_icon);
        iconInner.Children.Add(_glyph);

        _iconBox.Width = 48;
        _iconBox.Height = 48;
        _iconBox.CornerRadius = new CornerRadius(12);
        _iconBox.Margin = new Thickness(0, 0, 14, 0);
        _iconBox.VerticalAlignment = WVAlign.Center;
        _iconBox.Child = iconInner;

        // --- header (optional, shown when switching program) ---
        _header.FontSize = 11;
        _header.Margin = new Thickness(0, 0, 0, 8);
        _header.Visibility = Visibility.Collapsed;

        // --- name + percentage on one row ---
        _name.FontSize = 15; _name.FontWeight = FontWeights.SemiBold;
        _name.TextTrimming = TextTrimming.CharacterEllipsis;
        _name.VerticalAlignment = WVAlign.Bottom;

        _percent.FontSize = 19; _percent.FontWeight = FontWeights.Bold;
        _percent.HorizontalAlignment = WHAlign.Right; _percent.VerticalAlignment = WVAlign.Bottom;
        _percent.Margin = new Thickness(8, 0, 0, 0);

        var topRow = new Grid { Width = ColW };
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_name, 0);
        Grid.SetColumn(_percent, 1);
        topRow.Children.Add(_name);
        topRow.Children.Add(_percent);

        // --- volume bar ---
        _fill.Height = 8; _fill.CornerRadius = new CornerRadius(4);
        _fill.HorizontalAlignment = WHAlign.Left; _fill.Width = 0;

        _track.Height = 8; _track.Width = ColW; _track.CornerRadius = new CornerRadius(4);
        _track.Margin = new Thickness(0, 10, 0, 0);
        _track.HorizontalAlignment = WHAlign.Left;
        _track.Child = _fill;

        var textCol = new StackPanel { VerticalAlignment = WVAlign.Center };
        textCol.Children.Add(topRow);
        textCol.Children.Add(_track);

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_iconBox);
        row.Children.Add(textCol);

        var outer = new StackPanel();
        outer.Children.Add(_header);
        outer.Children.Add(row);

        _panel.CornerRadius = new CornerRadius(16);
        _panel.Padding = new Thickness(18, 16, 18, 16);
        _panel.BorderThickness = new Thickness(1);
        _panel.BorderBrush = Brushes.Transparent;
        _panel.Margin = new Thickness(28); // leave room for the drop shadow
        _panel.Effect = _shadow;
        _panel.Child = outer;

        Content = _panel;

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); FadeOut(); };

        SizeChanged += (_, _) => Reposition();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
        Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE,
            ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TRANSPARENT);
    }

    private void Reposition()
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Left + (wa.Width - ActualWidth) / 2;
        Top = wa.Bottom - ActualHeight - 72;
    }

    private void ApplyTheme(bool select)
    {
        var p = ThemeManager.Current();
        _panel.Background = p.PanelBg;
        _panel.BorderBrush = select ? p.Accent : Brushes.Transparent;
        _iconBox.Background = p.IconBg;
        _glyph.Foreground = p.Text;
        _header.Foreground = p.Accent;
        _name.Foreground = p.Text;
        _percent.Foreground = p.Text;
        _track.Background = p.Track;
        _fill.Background = p.Accent;
        _shadow.Opacity = p.IsDark ? 0.55 : 0.25;
    }

    private void Display(string name, ImageSource? icon, bool barVisible, double vol, string right, string? header)
    {
        ApplyTheme(header != null);

        if (header != null)
        {
            _header.Text = header;
            _header.Visibility = Visibility.Visible;
        }
        else
        {
            _header.Visibility = Visibility.Collapsed;
        }

        if (icon != null)
        {
            _icon.Source = icon;
            _icon.Visibility = Visibility.Visible;
            _glyph.Visibility = Visibility.Collapsed;
        }
        else
        {
            _icon.Visibility = Visibility.Collapsed;
            _glyph.Visibility = Visibility.Visible;
        }

        _name.Text = name;
        _track.Visibility = barVisible ? Visibility.Visible : Visibility.Collapsed;
        _fill.Width = barVisible ? Math.Clamp(vol, 0, 1) * ColW : 0;
        _percent.Text = right;

        ShowNow();
    }

    public void ShowVolume(string name, ImageSource? icon, double vol, bool mute, string? header)
        => Display(name, icon, true, vol, mute ? Strings.Muted : ((int)Math.Round(vol * 100)) + "%", header);

    public void ShowMessage(string name, ImageSource? icon, string msg)
        => Display(name, icon, false, 0, msg, null);

    private void ShowNow()
    {
        BeginAnimation(OpacityProperty, null); // release any running fade
        Opacity = 1;
        if (!IsVisible) Show();
        UpdateLayout();   // force measure so ActualWidth/Height are valid before positioning
        Reposition();
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void FadeOut()
    {
        var anim = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(280));
        anim.Completed += (_, _) => { if (Opacity == 0) Hide(); };
        BeginAnimation(OpacityProperty, anim);
    }
}
