using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    UIElement Rating(Work w)
    {
        var m = data.For(w);
        var r = Row();
        for (int i = 0; i < 5; i++)
        {
            var star = T("★", 25, m.Stars > i ? "#FFC27C" : Dim);
            if (m.Stars == i + .5)
                star.Foreground = FadeHalf();
            var b = B(star, () => { }, "Transparent", "左半颗与右半颗分别评分");
            b.Padding = new Thickness(1);
            int k = i;
            b.Click += (_, _) => Change(() => m.Stars = k + (Mouse.GetPosition(b).X < b.ActualWidth / 2 ? .5 : 1));
            r.Children.Add(b);
        }
        r.Children.Add(B(m.Stars > 0 ? m.Stars.ToString("0.0") + "  ×" : "未评分", () => Change(() => m.Stars = 0)));
        return r;
        static Brush FadeHalf() => new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0), GradientStops = [new(Paint("#FFC27C").Color, 0.5), new(Paint(Dim).Color, 0.5)] };
    }
    UIElement TrackRow(Work w, Group g, Track track)
    {
        bool now = w.Id == active?.Id && g.Key == currentGroup?.Key && track.Number == currentTrack?.Number;
        var end = Row(T(track.Subs.Count > 0 ? "CC   " : "", 12, Dim), T(Clock(track.Seconds), 13, Dim), Glyph(now && playing ? Pause : Play, () => TrackPlay(w, g, track), "播放章节"));
        var start = T(track.Number.ToString("00"), 14, now ? Pink : Dim);
        start.Width = 38;
        var name = B(T(track.Name, 14, now ? Pink : White), () => TrackPlay(w, g, track), "Transparent", track.Name);
        name.HorizontalContentAlignment = HorizontalAlignment.Left;
        return Box(Line(start, end, name), now ? "#24D25173" : "#09FFFFFF", 6, 6).Margin(0, 0, 0, 4);
    }
    void TrackPlay(Work w, Group g, Track track)
    {
        if (loaded && active?.Id == w.Id && currentGroup?.Key == g.Key && currentTrack?.Number == track.Number)
            Toggle();
        else
            Start(w, g.Key, track.Number);
        if (g.Video && !stage && loaded && active?.Id == w.Id)
        {
            stage = true;
            Draw();
        }
        overlay.Children.Clear();
        sideName = "";
    }
    FrameworkElement DetailPage(Work w)
    {
        var m = data.For(w);
        var group = w.Version(version);
        var actions = Row(Primary(m.State == 1 && group.Key == m.Group ? "▶  继续播放" : "▶  播放", () => Watch(w, group.Key)), Love(w),
            B("＋ 收藏夹", () => AddFavorite(w), Soft).Margin(0, 0, 10),
            Pick([.. states, "重置进度"], m.State, n =>
            {
                if (n == 3)
                {
                    if (active?.Id == w.Id)
                        Halt();
                    m.Positions.Clear();
                    m.Group = "";
                    m.State = 0;
                }
                else
                    m.State = n;
                Save();
                Draw();
            }));
        var info = Stack(T(Join(w.Id, w.Video ? "独立视频" : $"正篇 {w.Groups[0].Tracks.Count} 章"), 13, "#F1C9AB"), HeroTitle(w), Credits(w), Chips(w), Rating(w), actions.Margin(0, 9))
            .Place(HorizontalAlignment.Stretch, VerticalAlignment.Center).Margin(48, 64, 240);
        var top = Hero(w, info, 460);
        var body = Stack();
        body.Children.Add(Line(Heading(w.Description == "" ? "作品信息" : "作品简介"), Row(B("编辑资料", () => EditInfo(w), Soft).Margin(0, 0, 12), B("‹  返回", Back, Soft))));
        if (w.Original != "")
            body.Children.Add(T(w.Original, 15, Dim).Margin(0, 0, 0, 8));
        if (w.Description != "")
        {
            var desc = Para(w.Description);
            var expand = B("收起简介", () => { });
            expand.Click += (_, _) =>
            {
                bool show = desc.Visibility != Visibility.Visible;
                desc.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                expand.Content = show ? "收起简介" : "展开简介";
            };
            body.Children.Add(desc);
            body.Children.Add(expand.Place(HorizontalAlignment.Left, VerticalAlignment.Center));
        }
        var personal = Flow();
        foreach (var tag in m.Tags)
            personal.Children.Add(Choice(tag + " ×", () => Change(() => m.Tags.Remove(tag)), true));
        personal.Children.Add(Choice("＋ 个人标签", () => { var s = Prompt(this, "个人标签"); if (s != "" && !m.Tags.Contains(s)) Change(() => m.Tags.Add(s)); }));
        body.Children.Add(personal.Margin(0, 8));
        var buttons = Flow();
        foreach (var g in w.Groups)
            buttons.Children.Add(Choice(g.Name, () => { version = g.Key; Draw(); }, group == g));
        string[] formats = group.Tracks.SelectMany(t => t.Files).Select(p => Path.GetExtension(p).TrimStart('.').ToUpperInvariant()).Distinct().ToArray();
        body.Children.Add(Line(buttons, formats.Length > 1 ? Pick(formats, Array.IndexOf(formats, m.Quality == "" ? data.Quality : m.Quality), k =>
        {
            m.Quality = formats[k];
            Save();
            if (loaded && active?.Id == w.Id && currentGroup?.Key == group.Key)
                Reload();
            else
                Draw();
        }) : T(formats[0], 14, Dim)).Margin(0, 18, 0, 11));
        foreach (var t in group.Tracks)
            body.Children.Add(TrackRow(w, group, t));
        if (w.Pictures.Count > 0)
        {
            body.Children.Add(Heading("播放背景", B("恢复默认", () => Change(() => m.Picture = ""), Soft)));
            var gallery = Flow();
            foreach (var path in w.Pictures)
            {
                var pic = Picture(path, 360);
                pic.Width = 168;
                pic.Height = 100;
                Round(pic, 7);
                var item = B(pic, () => Change(() => m.Picture = Path.GetRelativePath(w.Folder, path)), data.Background(w) == path ? Pink : Soft, Path.GetFileName(path) + " · 设为背景");
                item.Padding = new Thickness(3);
                gallery.Children.Add(item.Margin(0, 0, 10, 10));
            }
            body.Children.Add(gallery);
        }
        return Stack(top, body.Margin(46, 0, 46, 48));
    }
}
