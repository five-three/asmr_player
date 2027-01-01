using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    const string Heart = "\uEB51", HeartOn = "\uEB52", Play = "\uE768", Pause = "\uE769";
    Button Love(Work w) => Glyph(data.Fav(w) ? HeartOn : Heart, () => ToggleFavorite(w), data.Fav(w) ? "取消收藏" : "收藏", data.Fav(w), 19);
    void ToggleFavorite(Work w) => Change(() => { var set = data.Lists["我的收藏"]; if (!set.Remove(w.Id)) set.Add(w.Id); });
    void Details(Work w) => Go("详情", w);
    void Watch(Work w, string? group = null)
    {
        if (active?.Id != w.Id || !loaded || group != null && group != currentGroup?.Key)
            Start(w, group);
        else if (!playing)
            Toggle();
        if (loaded && active?.Id == w.Id)
        {
            stage = true;
            HideMini();
            Draw(false);
            Wake();
        }
    }
    void Quick(Work w)
    {
        if (w.Version(data.For(w).Group).Video)
            Watch(w);
        else if (active?.Id == w.Id && loaded)
            Toggle();
        else
            Start(w);
    }
    UIElement Tile(Work w, bool resume)
    {
        var m = data.For(w);
        var version = w.Version(m.Group);
        var pos = m.At(version.Key);
        var tr = version.Tracks.FirstOrDefault(t => t.Number == pos.Number) ?? version.Tracks[0];
        var face = Layers(T(w.Title, 19, Dim, true).Place(HorizontalAlignment.Center, VerticalAlignment.Center), Picture(w.Cover, fallback: w.Art));
        face.Background = Paint("#392430");
        if (resume && tr.Seconds > 0)
            face.Children.Add(new ProgressBar { Value = 100 * pos.Time / tr.Seconds, Height = 4, BorderThickness = new Thickness(0), Foreground = Paint(Pink), Background = Paint("#66231C22"), VerticalAlignment = VerticalAlignment.Bottom });
        Round(face);
        var thumb = B(face, () => Details(w));
        thumb.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        thumb.VerticalContentAlignment = VerticalAlignment.Stretch;
        thumb.Padding = new Thickness(0);
        var quick = Glyph(Play, () => Quick(w), "快捷播放", false, 15).Place(HorizontalAlignment.Right, VerticalAlignment.Bottom).Margin(8, 8, 8, 8);
        quick.Background = Paint(Pink);
        var heart = Love(w).Place(HorizontalAlignment.Right, VerticalAlignment.Top).Margin(4, 4, 4, 4);
        heart.Background = Paint("#920E0910");
        var poster = Layers(thumb, quick, heart);
        poster.Height = 120;
        poster.SizeChanged += (_, _) => poster.Height = Math.Max(88, poster.ActualWidth * .5625);
        void Hover(bool on)
        {
            quick.Opacity = on ? 1 : 0;
            quick.IsHitTestVisible = on;
            heart.Opacity = on || data.Fav(w) ? 1 : 0;
            heart.IsHitTestVisible = heart.Opacity > 0;
        }
        Hover(false);
        poster.MouseEnter += (_, _) => Hover(true);
        poster.MouseLeave += (_, _) => Hover(false);
        poster.IsKeyboardFocusWithinChanged += (_, _) => Hover(poster.IsKeyboardFocusWithin);
        if (w.Video)
            poster.Children.Add(Box(T("视频", 11), "#AA110A10", 5, 5).Place(HorizontalAlignment.Left, VerticalAlignment.Top).Margin(6, 6));
        var name = B(T(w.Title, 15, White, true), () => Details(w), "Transparent", w.Title);
        name.HorizontalContentAlignment = HorizontalAlignment.Left;
        name.Padding = new Thickness(0, 9, 0, 4);
        return Stack(poster, name, T(resume ? $"第 {tr.Number:00} 章   ·   {Clock(pos.Time)}" : Join(w.Voice, w.Duration > 0 ? Clock(w.Duration) : ""), 12, Dim)).Margin(8, 0, 8, 20);
    }
    int cols => Math.Min(data.Columns, Math.Max(3, (int)(ActualWidth / 215)));

    FrameworkElement Cards(IEnumerable<Work> items, bool resume = false, bool single = false)
    {
        var list = items.ToList();
        if (list.Count == 0)
            return T("暂无符合条件的作品", 15, Dim).Margin(0, 24);
        var grid = new Grid();
        for (int k = 0; k < cols; k++)
            grid.ColumnDefinitions.Add(new());
        int index = 0;
        var rowCount = single ? cols : browse.ResultCount;
        foreach (var w in list.Take(rowCount))
        {
            if (index % cols == 0)
                grid.RowDefinitions.Add(new()
                {
                    Height = GridLength.Auto
                });
            var tile = Tile(w, resume);
            Grid.SetColumn(tile, index % cols);
            Grid.SetRow(tile, index / cols);
            grid.Children.Add(tile);
            index++;
        }
        var s = Stack(grid.Margin(-8, 0, -8));
        if (!single && list.Count > index)
            s.Children.Add(B($"再显示 {Math.Min(30, list.Count - index)} 部", () => { browse.ResultCount += 30; Draw(); }, Soft));
        return s;
    }
    Grid WorkRow(Work w, string? meta = null, string? extra = null)
    {
        var img = Picture(w.Cover, 210);
        img.Width = 84;
        img.Height = 49;
        Round(img, 6);
        var name = B(Stack(T(w.Title, 15, White, true), T(meta ?? Join(w.Voice, w.Circle), 12, Dim).Margin(0, 4)), () => Details(w));
        name.HorizontalContentAlignment = HorizontalAlignment.Left;
        var end = Row(T(extra ?? Join(states[data.For(w).State], Clock(w.Duration)), 13, Dim).Margin(0, 0, 22), Love(w), Glyph(Play, () => Quick(w), "快捷播放"));
        return Line(B(img, () => Details(w)), end, name).Margin(0, 3, 0, 3);
    }
}
