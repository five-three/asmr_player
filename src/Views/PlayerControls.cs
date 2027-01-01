using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    void RefreshTransport()
    {
        updating = true;
        foreach (var slider in sliders)
        {
            slider.Maximum = Math.Max(1, max);
            slider.Value = position;
        }
        foreach (var t in times)
            t.Text = Clock(t.Tag == null ? position : max);
        foreach (var t in playIcons)
            t.Text = playing ? Pause : Play;
        int idx = Captions.Locate(cues, position - data.Offset);
        var text = idx >= 0 && data.Captions ? cues[idx].Text : "";
        foreach (var t in movieLines)
        {
            t.Text = text;
            t.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
        }
        if (miniText != null)
            miniText.Text = text;
        UpdateMiniTime();
        if (idx != cueIndex && sideName == "字幕")
        {
            if (cueIndex >= 0 && cueIndex < cueButtons.Count)
                cueButtons[cueIndex].Background = Brushes.Transparent;
            if (idx >= 0 && idx < cueButtons.Count)
            {
                cueButtons[idx].Background = Paint("#58E64D6E");
                if (!overlay.IsMouseOver)
                    cueButtons[idx].BringIntoView();
            }
        }
        cueIndex = idx;
        updating = false;
    }
    Grid Timeline()
    {
        var slider = Range(position, 0, Math.Max(1, max), v => { if (!updating) Seek(v); }, .1);
        var l = T(Clock(position), 12, Dim);
        var r = T(Clock(max), 12, Dim);
        r.Tag = true;
        sliders.Add(slider);
        times.Add(l);
        times.Add(r);
        return Line(l, r, slider.Margin(11, 0, 11));
    }
    Button PauseButton(bool large = false)
    {
        var b = Glyph(playing ? Pause : Play, Toggle, "播放 / 暂停", false, large ? 23 : 16);
        var t = (TextBlock)b.Content;
        playIcons.Add(t);
        t.Foreground = Paint(Paper);
        b.Background = Paint(White);
        b.Width = b.Height = large ? 52 : 37;
        Round(b, 26);
        return b;
    }
    StackPanel Controls(bool large = false)
    {
        var buttons = Row(Glyph("\uE892", () => Next(-1), "上一章"), PauseButton(large).Margin(16, 0, 16), Glyph("\uE893", () => Next(1), "下一章"));
        if (large)
        {
            buttons.Children.Insert(0, B($"−{data.Seek}s", () => Seek(position - data.Seek)).Margin(0, 0, 18));
            buttons.Children.Add(B($"+{data.Seek}s", () => Seek(position + data.Seek)).Margin(18));
        }
        buttons.HorizontalAlignment = HorizontalAlignment.Center;
        return buttons;
    }
    StackPanel AudioControls()
    {
        var vol = Range(data.Volume, 0, 100, v => { data.Volume = v; data.Muted = false; ApplyVolume(); });
        vol.Width = 68;
        return Row(Glyph("\uE8EE", () => Change(() => data.Loop = !data.Loop), "作品循环", data.Loop), Glyph(data.Muted ? "\uE74F" : "\uE767", () => { data.Muted = !data.Muted; ApplyVolume(); Draw(); }, "静音"), vol);
    }
    Border Dock()
    {
        var w = active!;
        var pic = Picture(w.Cover, 160);
        pic.Width = 72;
        pic.Height = 48;
        Round(pic, 6);
        var tr = currentTrack ?? w.Version(data.For(w).Group).Tracks.FirstOrDefault(t => t.Number == data.For(w).At(data.For(w).Group).Number) ?? w.Groups[0].Tracks[0];
        if (!loaded && currentTrack == null)
        {
            max = tr.Seconds;
            position = data.For(w).At(data.For(w).Group).Time;
        }
        void Open()
        {
            if (!loaded)
                Start(w);
            if (!loaded)
                return;
            stage = true;
            HideMini();
            Draw();
            Wake();
        }
        var name = Stack(T(w.Title, 14, White, true), T($"{tr.Number:00}  ·  {tr.Name}", 12, Dim).Margin(0, 4));
        name.MaxWidth = Math.Clamp(ActualWidth * .23 - 145, 80, 210);
        var left = Row(B(pic, Open), B(name, Open), Love(w));
        var right = Row(AudioControls(), Glyph("\uE8FD", Queue, "播放列表"), Glyph("\uEE49", ToggleMini, "迷你播放器"), Glyph("\uE740", Open, "沉浸播放"));
        var center = Stack(Controls(), Timeline());
        center.MaxWidth = 530;
        return Box(Line(left, right, center.Margin(15, 0, 15)), "#FF1B171E", 11, 0);
    }
    void Queue()
    {
        if (active == null)
            return;
        if (sideName == "章节")
        {
            Back();
            return;
        }
        var g = currentGroup ?? active.Version(data.For(active).Group);
        var items = Stack(T(Join(active.Title, g.Name), 15, Dim).Margin(0, 0, 0, 18));
        foreach (var t in g.Tracks)
            items.Children.Add(TrackRow(active, g, t));
        items.Children.Add(T(data.Loop ? "作品循环" : "播完当前作品后停止", 13, Dim).Margin(0, 18));
        Sheet("播放列表", items, "章节");
    }
    void Lyrics()
    {
        if (sideName == "字幕")
        {
            Back();
            return;
        }
        var lines = Stack();
        cueButtons.Clear();
        if (cues.Count == 0)
            lines.Children.Add(T("本章暂无可用字幕", 14, Dim));
        foreach (var c in cues)
        {
            var b = B(Line(T(Clock(c.From), 12, Dim).Margin(0, 0, 14), null, Para(c.Text, 14, White)), () => Seek(c.From + data.Offset));
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            cueButtons.Add(b);
            lines.Children.Add(b);
        }
        Sheet("字幕列表", lines, "字幕");
        cueIndex = -1;
        RefreshTransport();
        Dispatcher.BeginInvoke(() => { if (cueIndex >= 0 && cueIndex < cueButtons.Count) cueButtons[cueIndex].BringIntoView(); });
    }
}
