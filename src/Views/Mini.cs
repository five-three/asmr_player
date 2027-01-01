using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Effects;
using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    Window? mini;
    TextBlock? miniText, miniIcon, miniClock;
    Slider? miniSlider;
    FrameworkElement? miniChrome;
    string recording = "";
    bool passthrough, registered;
    HwndSource? miniSource;
    const int toggleId = 0x6A13;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint flags, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetStyle(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetStyle(IntPtr hwnd, int index, int style);
    void Register()
    {
        Unregister();
        if (miniSource == null || App.Test)
            return;
        var args = data.Keys["鼠标穿透"].Split('+');
        if (!Enum.TryParse<Key>(args.Last(), out var key) || !Enum.IsDefined(key))
            return;
        uint mod = 0x4000u;
        if (args.Contains("Ctrl"))
            mod |= 2;
        if (args.Contains("Alt"))
            mod |= 1;
        if (args.Contains("Shift"))
            mod |= 4;
        if (mod == 0x4000u)
            return;
        registered = RegisterHotKey(miniSource.Handle, toggleId, mod, (uint)KeyInterop.VirtualKeyFromKey(key));
        if (!registered)
            Notify("穿透快捷键已被占用，请在设置中重新绑定。");
    }
    void Unregister()
    {
        if (registered && miniSource != null)
        {
            if (passthrough)
                Pass();
            UnregisterHotKey(miniSource.Handle, toggleId);
        }
        registered = false;
    }
    IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x312 && w.ToInt32() == toggleId)
        {
            Pass();
            handled = true;
        }
        return IntPtr.Zero;
    }
    void Pass()
    {
        if (miniSource == null || !registered)
            return;
        var handle = miniSource.Handle;
        int style = GetStyle(handle, -20);
        SetStyle(handle, -20, passthrough ? style & ~32 : style | 32);
        passthrough = (GetStyle(handle, -20) & 32) != 0;
        Wake();
        RefreshMini();
    }
    void ToggleMini()
    {
        if (mini != null)
        {
            HideMini();
            Activate();
            return;
        }
        if (active == null)
        {
            Notify("请先播放一部作品");
            return;
        }
        if (stage)
            LeaveStage();
        var area = SystemParameters.WorkArea;
        var m = mini = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            ShowInTaskbar = false,
            Title = "asmr_player · 迷你播放器",
            ResizeMode = ResizeMode.CanResizeWithGrip,
            Background = Brushes.Transparent,
            ShowActivated = !App.Test,
            Width = Math.Clamp(data.Width, 410, Math.Max(410, area.Width)),
            Height = Math.Clamp(data.Height, 172, Math.Max(172, area.Height)),
            MinWidth = 410,
            MinHeight = 172,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        m.Left = App.Test ? -10000 : data.Left == -1 ? area.Right - m.Width - 22 : Math.Clamp(data.Left, SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100);
        m.Top = data.Top == -1 ? area.Bottom - m.Height - 22 : Math.Clamp(data.Top, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60);
        m.PreviewKeyDown += Keys;
        m.MouseMove += (_, _) => Wake();
        m.MouseLeftButtonDown += (_, e) =>
        {
            for (var p = e.OriginalSource as DependencyObject; p is Visual; p = VisualTreeHelper.GetParent(p))
                if (p is Button or Slider or System.Windows.Controls.Primitives.ResizeGrip)
                    return;
            if (e.ClickCount == 2)
            {
                HideMini();
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
                Activate();
            }
            else if (e.ButtonState == MouseButtonState.Pressed)
            {
                m.DragMove();
                var bounds = SystemParameters.WorkArea;
                if (Math.Abs(m.Left - bounds.Left) < 16)
                    m.Left = bounds.Left;
                if (Math.Abs(m.Top - bounds.Top) < 16)
                    m.Top = bounds.Top;
                if (Math.Abs(m.Left + m.ActualWidth - bounds.Right) < 16)
                    m.Left = bounds.Right - m.ActualWidth;
                if (Math.Abs(m.Top + m.ActualHeight - bounds.Bottom) < 16)
                    m.Top = bounds.Bottom - m.ActualHeight;
            }
        };
        m.SourceInitialized += (_, _) => { miniSource = HwndSource.FromHwnd(new WindowInteropHelper(m).Handle); miniSource.AddHook(Hook); Register(); };
        m.Closing += (_, _) =>
        {
            data.Left = m.Left;
            data.Top = m.Top;
            data.Width = m.ActualWidth;
            data.Height = m.ActualHeight;
            Unregister();
            miniSource?.RemoveHook(Hook);
            miniSource = null;
            mini = null;
            miniIcon = miniText = miniClock = null;
            miniSlider = null;
            miniVideo = null;
            miniChrome = null;
            if (!closing)
                Save();
        };
        m.Show();
        RefreshMini();
        Wake();
    }
    void HideMini() => mini?.Close();
    void UpdateMiniTime()
    {
        if (miniIcon != null)
            miniIcon.Text = playing ? Pause : Play;
        if (miniClock != null)
            miniClock.Text = Clock(position);
        if (miniSlider != null)
        {
            miniSlider.Maximum = Math.Max(1, max);
            miniSlider.Value = position;
        }
    }
    void RefreshMini()
    {
        if (mini == null || active == null)
            return;
        var w = active;
        mini.Topmost = !App.Test && data.Pin;
        mini.Opacity = data.Opacity / 100;
        var panel = Layers();
        panel.ClipToBounds = true;
        miniVideo = null;
        var text = miniText = T("", data.Mini == 2 ? 23 : 17, data.Ink, true);
        text.TextAlignment = TextAlignment.Center;
        text.TextWrapping = TextWrapping.Wrap;
        text.FontFamily = new FontFamily(data.Font);
        text.Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Color = Colors.Black };
        var pin = Glyph("\uE718", () => { data.Pin = !data.Pin; RefreshMini(); }, "置顶", data.Pin);
        var pass = Glyph("\uE962", Pass, "鼠标穿透  " + data.Keys["鼠标穿透"], passthrough);
        pass.IsEnabled = registered;
        var mode = Pick(layouts, data.Mini, i => { data.Mini = i; RefreshMini(); Save(); });
        var alpha = Range(data.Opacity, 20, 100, v => { data.Opacity = v; if (mini != null) mini.Opacity = v / 100; });
        alpha.Width = 62;
        alpha.ToolTip = "透明度";
        var head = Line(mode, Row(alpha, pin, pass, Glyph("\uE8BB", HideMini, "关闭小窗")));
        var button = Glyph(playing ? Pause : Play, Toggle, "播放 / 暂停");
        miniIcon = (TextBlock)button.Content;
        miniSlider = Range(position, 0, Math.Max(1, max), v => { if (!updating) Seek(v); }, .1);
        miniClock = T("", 12);
        var bottom = Line(Row(Glyph("\uE892", () => Next(-1), "上一章"), button, Glyph("\uE893", () => Next(1), "下一章")), miniClock, miniSlider.Margin(10, 0, 10));
        miniChrome = Layers(Box(head, "#95140E15", 3, 0).Place(HorizontalAlignment.Stretch, VerticalAlignment.Top),
            Box(bottom, "#CA140E15", 3, 0).Place(HorizontalAlignment.Stretch, VerticalAlignment.Bottom));
        if (data.Mini == 0)
        {
            if (currentGroup?.Video == true)
                panel.Children.Add(miniVideo = new Image { Source = frame, Stretch = Stretch.Uniform });
            else
            {
                var bg = Picture(data.Background(w), 480, fallback: w.Art);
                bg.Effect = new BlurEffect { Radius = data.Blur };
                bg.Opacity = .45;
                panel.Children.Add(bg);
                var art = Picture(data.Background(w), 1080, Stretch.Uniform, w.Art);
                art.Opacity = data.Light / 100;
                art.LayoutUpdated += Fit;
                void Fit(object? sender, EventArgs args)
                {
                    if (art.Source == null || panel.ActualHeight <= 0)
                        return;
                    var ratio = panel.ActualWidth / panel.ActualHeight / (art.Source.Width / art.Source.Height);
                    art.Stretch = data.Fit == 2 || data.Fit == 0 && Math.Min(ratio, 1 / ratio) >= .95 ? Stretch.UniformToFill : Stretch.Uniform;
                }
                art.Unloaded += (_, _) => art.LayoutUpdated -= Fit;
                panel.Children.Add(art);
            }
            panel.Children.Add(Tint("#0011090E", "#8F11090E", true));
            text.VerticalAlignment = VerticalAlignment.Bottom;
            panel.Children.Add(text.Margin(15, 40, 15, 53));
        }
        else if (data.Mini == 1)
        {
            var pic = Picture(w.Cover, 300);
            pic.Width = 110;
            pic.Height = 76;
            Round(pic);
            text.TextAlignment = TextAlignment.Left;
            panel.Children.Add(Line(pic, null, Stack(T(w.Title, 14, White, true), T(currentTrack?.Name ?? "", 12, Dim), text).Margin(12)).Margin(10, 47, 10, 45));
        }
        else
            panel.Children.Add(text.Margin(12, 44, 12, 44));
        panel.Children.Add(miniChrome);
        if (passthrough)
            panel.Children.Add(Box(T("穿透中 · " + data.Keys["鼠标穿透"] + " 解除", 12), "#D51A141C", 5).Place(HorizontalAlignment.Center, VerticalAlignment.Top));
        mini.Content = Box(panel, Paper, 0, 10);
        RefreshTransport();
    }
}
