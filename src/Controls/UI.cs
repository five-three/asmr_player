using System.Windows.Media.Effects;
using System.Windows.Controls.Primitives;

namespace Asmr;

public static class UI
{
    public const string White = "#FFF8F7", Dim = "#B9ACB7", Paper = "#110F13", Card = "#1E1A20", Soft = "#17FFFFFF";
    public static string Pink = "#ED506C";
    public static SolidColorBrush Paint(string s)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
        b.Freeze();
        return b;
    }
    public static T Margin<T>(this T e, double l = 0, double t = 0, double r = 0, double b = 0) where T : FrameworkElement
    {
        e.Margin = new Thickness(l, t, r, b);
        return e;
    }
    public static T Place<T>(this T e, HorizontalAlignment x, VerticalAlignment y) where T : FrameworkElement
    {
        e.HorizontalAlignment = x;
        e.VerticalAlignment = y;
        return e;
    }
    public static StackPanel Stack(params UIElement[] items)
    {
        var s = new StackPanel();
        foreach (var e in items)
            s.Children.Add(e);
        return s;
    }
    public static StackPanel Row(params UIElement[] items)
    {
        var s = Stack(items);
        s.Orientation = Orientation.Horizontal;
        s.VerticalAlignment = VerticalAlignment.Center;
        return s;
    }
    public static WrapPanel Flow(params UIElement[] items)
    {
        var s = new WrapPanel();
        foreach (var e in items)
            s.Children.Add(e);
        return s;
    }
    public static Grid Layers(params UIElement[] items)
    {
        var s = new Grid();
        foreach (var e in items)
            s.Children.Add(e);
        return s;
    }
    public static Grid Line(UIElement a, UIElement? end = null, UIElement? mid = null)
    {
        var g = new Grid();
        foreach (var u in new[] { mid == null ? GridUnitType.Star : GridUnitType.Auto, GridUnitType.Star, GridUnitType.Auto })
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, u) });
        if (mid == null)
            g.ColumnDefinitions[1].Width = new GridLength(0);
        void Add(UIElement? e, int n)
        {
            if (e == null)
                return;
            Grid.SetColumn(e, n);
            g.Children.Add(e);
        }
        Add(a, 0);
        Add(end, 2);
        Add(mid, 1);
        return g;
    }
    public static Border Box(UIElement e, string color = Card, double pad = 16, double radius = 12) => new() { Background = Paint(color), Child = e, Padding = new Thickness(pad), CornerRadius = new(radius) };
    public static TextBlock T(string text, double size = 14, string color = White, bool bold = false) => new() { Text = text, FontSize = size, Foreground = Paint(color), VerticalAlignment = VerticalAlignment.Center, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis };
    public static TextBlock Para(string s, double size = 14, string color = Dim)
    {
        var t = T(s, size, color);
        t.TextWrapping = TextWrapping.Wrap;
        t.LineHeight = size * 1.8;
        return t;
    }
    public static Button B(object content, Action go, string bg = "Transparent", string? tip = null)
    {
        var b = new Button { Content = content, Background = Paint(bg), ToolTip = tip };
        b.Click += (_, _) => go();
        return b;
    }
    public static Button Glyph(string icon, Action go, string tip, bool on = false, double size = 17)
    {
        var t = T(icon, size, on ? Pink : White);
        t.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        var b = B(t, go, "Transparent", tip);
        b.Padding = new Thickness(9);
        return b;
    }
    public static Button Primary(string title, Action a)
    {
        var b = B(T(title, 15, White, true), a, Pink);
        b.Padding = new Thickness(22, 12, 22, 12);
        return b;
    }
    public static Button Choice(string title, Action a, bool active = false)
    {
        var b = B(T(title, 13, active ? Pink : White), a, active ? "#33BD516E" : Soft);
        return b.Margin(0, 0, 8, 7);
    }
    public static Grid Heading(string title, UIElement? right = null) => Line(T(title, 21, White, true), right).Margin(0, 20, 0, 15);
    public static ScrollViewer Scroll(UIElement e) => new() { Content = e, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    public static Button Pick(string[] values, int selected, Action<int> change, string label = "")
    {
        var b = B((label.Length > 0 ? label + "   " : "") + values[Math.Clamp(selected, 0, values.Length - 1)] + "   ⌄", () => { }, Soft);
        b.Click += (_, _) =>
        {
            var m = new ContextMenu { PlacementTarget = b, Placement = PlacementMode.Bottom, Background = Paint(Card), Foreground = Brushes.White };
            for (int j = 0; j < values.Length; j++)
            {
                int k = j;
                var item = new MenuItem { Header = (j == selected ? "✓  " : "    ") + values[j], Padding = new Thickness(12, 7, 18, 7) };
                item.Click += (_, _) => change(k);
                m.Items.Add(item);
            }
            m.IsOpen = true;
        };
        return b;
    }
    public static Slider Range(double value, double min, double max, Action<double> set, double step = 1)
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = value, Foreground = Paint(Pink), SmallChange = step, TickFrequency = step, IsSnapToTickEnabled = true };
        s.ValueChanged += (_, e) => set(e.NewValue);
        return s;
    }
    public static LinearGradientBrush Fade(string a, string b, bool vertical = false) => new((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), vertical ? 90 : 0);
    public static Border Tint(string a, string b, bool vertical = false) => new() { Background = Fade(a, b, vertical), IsHitTestVisible = false };
    public static void Round(FrameworkElement e, double radius = 10)
    {
        e.SizeChanged += (_, _) => e.Clip = new RectangleGeometry(new Rect(e.RenderSize), radius, radius);
    }
    public static string Prompt(Window owner, string title, string value = "")
    {
        var w = new Window { Owner = owner, Title = title, Width = 410, Height = 210, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false };
        var input = new TextBox { Text = value, MaxLength = 128 };
        var yes = Primary("确定", () => w.DialogResult = true);
        yes.IsDefault = true;
        w.Content = Stack(T(title, 18, White, true), input.Margin(0, 12, 0, 12), Row(B("取消", w.Close), yes).Place(HorizontalAlignment.Right, VerticalAlignment.Center)).Margin(20, 16, 20, 16);
        w.Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        return w.ShowDialog() == true ? input.Text.Trim() : "";
    }
    static readonly Dictionary<string, BitmapSource> memory = new(StringComparer.OrdinalIgnoreCase);
    static readonly SemaphoreSlim readers = new(3);
    public static void Invalidate() => memory.Clear();
    public static Image Picture(string path, int width = 440, Stretch stretch = Stretch.UniformToFill, IEnumerable<string>? fallback = null)
    {
        var target = new Image { Stretch = stretch, ClipToBounds = true, IsHitTestVisible = false };
        if (path == "")
            return target;
        RenderOptions.SetBitmapScalingMode(target, BitmapScalingMode.HighQuality);
        string key = width + "|" + path;
        if (memory.TryGetValue(key, out var existing))
        {
            target.Source = existing;
            return target;
        }
        target.Loaded += async (_, _) =>
        {
            if (target.Source != null)
                return;
            await readers.WaitAsync();
            try
            {
                if (!target.IsLoaded)
                    return;
                if (!memory.TryGetValue(key, out var image))
                {
                    image = await Task.Run(() => new[] { path }.Concat(fallback ?? []).Distinct().Where(p => p != "").Select(p => Decode(p, width)).FirstOrDefault(b => b != null));
                    if (image == null)
                        return;
                    if (memory.Count >= 64)
                        memory.Remove(memory.Keys.First());
                    memory[key] = image;
                }
                target.Source = image;
            }
            finally { readers.Release(); }
        };
        return target;
    }
    static BitmapSource? Decode(string path, int width)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = file;
            b.DecodePixelWidth = width;
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch { return null; }
    }
    public static Grid Hero(Work w, UIElement front, double h)
    {
        var img = Picture(w.Back, 1680, fallback: w.Art);
        img.VerticalAlignment = VerticalAlignment.Center;
        var g = Layers(img, Tint("#F2100B10", "#000D0910"), Tint("#500E0911", "#000E0911", true), new Border { Background = new LinearGradientBrush { StartPoint = new(.5, .63), EndPoint = new(.5, 1), GradientStops = [new(Color.FromArgb(0, 17, 15, 19), 0), new(Paint(Paper).Color, 1)] } }, front);
        g.Background = Paint("#321F2B");
        g.ClipToBounds = true;
        g.Height = h;
        return g;
    }
}
