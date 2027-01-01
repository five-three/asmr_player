using System.ComponentModel;
using System.Windows.Media.Effects;
using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    void LeaveStage()
    {
        if (restoreFull)
            Full();
        stage = false;
        movieLines.Clear();
        videoView = null;
        topControls = bottomControls = null;
        cinema = null;
        Draw();
    }
    void Full()
    {
        if (active == null)
            return;
        if (!stage)
        {
            if (!loaded && currentTrack == null)
                Start(active);
            if (!loaded && currentTrack == null)
                return;
            stage = true;
            HideMini();
            Draw();
            Wake();
        }
        if (!restoreFull)
        {
            beforeFull = WindowState;
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = beforeFull;
        }
        restoreFull = !restoreFull;
    }
    void StagePage()
    {
        var w = active!;
        movieLines.Clear();
        cinema = Layers();
        cinema.Background = Brushes.Black;
        cinema.ClipToBounds = true;
        content.Children.Add(cinema);
        var path = data.Background(w);
        if (currentGroup?.Video == true)
        {
            videoView = new Image { Source = frame, Stretch = Stretch.Uniform };
            cinema.Children.Add(videoView);
        }
        else
        {
            var bg = Picture(path, 760, fallback: w.Art);
            bg.Effect = new BlurEffect { Radius = data.Blur };
            bg.Opacity = .42;
            var art = Picture(path, 1920, Stretch.Uniform, w.Art);
            void Fit()
            {
                if (art.Source == null || cinema == null || cinema.ActualHeight < 1)
                    return;
                var ratio = cinema.ActualWidth / cinema.ActualHeight / (art.Source.Width / art.Source.Height);
                art.Stretch = data.Fit == 2 || data.Fit == 0 && Math.Min(ratio, 1 / ratio) >= .95 ? Stretch.UniformToFill : Stretch.Uniform;
            }
            art.Loaded += (_, _) => Fit();
            cinema.SizeChanged += (_, _) => Fit();
            art.Opacity = data.Light / 100;
            var source = DependencyPropertyDescriptor.FromProperty(Image.SourceProperty, typeof(Image));
            EventHandler handler = (_, _) => Fit();
            source.AddValueChanged(art, handler);
            art.Unloaded += (_, _) => source.RemoveValueChanged(art, handler);
            cinema.Children.Add(bg);
            cinema.Children.Add(art);
        }
        var text = T("", data.Size, data.Ink);
        text.TextAlignment = TextAlignment.Center;
        text.TextWrapping = TextWrapping.Wrap;
        text.FontFamily = new FontFamily(data.Font);
        text.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = data.Shadow, ShadowDepth = data.Shadow > 0 ? 1 : 0, Opacity = .98 };
        text.Background = new SolidColorBrush(Color.FromArgb((byte)(data.Shade * 2.55), 10, 5, 8));
        text.Padding = new Thickness(14, 6, 14, 6);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        var caption = Layers();
        caption.VerticalAlignment = VerticalAlignment.Bottom;
        if (data.Outline > 0)
        {
            for (int k = 0; k < 8; k++)
            {
                var edge = T("", data.Size, "#000000");
                edge.TextAlignment = text.TextAlignment;
                edge.TextWrapping = text.TextWrapping;
                edge.FontFamily = text.FontFamily;
                edge.Padding = text.Padding;
                edge.HorizontalAlignment = text.HorizontalAlignment;
                edge.RenderTransform = new TranslateTransform(data.Outline * Math.Cos(k * Math.PI / 4), data.Outline * Math.Sin(k * Math.PI / 4));
                caption.Children.Add(edge);
                movieLines.Add(edge);
            }
        }
        caption.Children.Add(text);
        cinema.SizeChanged += (_, e) => caption.Margin = new Thickness(50, 0, 50, e.NewSize.Height * data.Bottom / 100);
        cinema.Children.Add(caption);
        movieLines.Add(text);
        var left = Row(Glyph("\uE72B", LeaveStage, "返回"), Stack(T(w.Title, 18, White, true), T(Join(currentGroup?.Name ?? "", currentTrack?.Name ?? ""), 13, Dim)).Margin(10));
        left.MaxWidth = Math.Max(360, ActualWidth - 510);
        ((FrameworkElement)left.Children[1]).MaxWidth = left.MaxWidth - 55;
        var right = Row(Love(w), B("背景", () => Sheet("画面设置", Appearance())), B("CC  字幕设置", () => Sheet("电影字幕", SubtitleSettings(), "cc")), B("字幕列表", Lyrics), B("章节", Queue));
        topControls = Box(Line(left, right), "#7710090F", 20, 0).Place(HorizontalAlignment.Stretch, VerticalAlignment.Top).Margin(0, 29);
        bottomControls = Box(Stack(Timeline(), Line(AudioControls(), Row(Glyph("\uEE49", ToggleMini, "迷你播放器"), Glyph("\uE740", Full, "全屏")), Controls(true)).Margin(0, 8)), "#8310090F", 26, 0).Place(HorizontalAlignment.Stretch, VerticalAlignment.Bottom);
        cinema.Children.Add(topControls);
        cinema.Children.Add(bottomControls);
        cinema.MouseMove += (_, _) => Wake();
        RefreshTransport();
        Wake();
    }
}
