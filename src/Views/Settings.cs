using Microsoft.Win32;
using static Asmr.UI;

namespace Asmr;

public partial class Main
{
    readonly string[] layouts = ["画中画", "横向小窗", "桌面字幕"];
    static Grid Setting(string name, FrameworkElement control)
    {
        control.MaxWidth = 260;
        return Line(T(name), control).Margin(0, 6, 0, 6);
    }
    Grid Adjust(string name, double value, double min, double max, Action<double> update, double step = 1)
    {
        var number = T(value.ToString("0.##"), 13, Pink);
        number.Width = 46;
        var s = Range(value, min, max, v => { number.Text = v.ToString("0.##"); update(v); }, step);
        s.Width = 160;
        void Commit()
        {
            Save();
            if (stage)
                Draw();
            RefreshMini();
        }
        s.PreviewMouseLeftButtonUp += (_, _) => Commit();
        s.LostKeyboardFocus += (_, _) => Commit();
        return Setting(name, Row(number, s));
    }
    void SetOption(Action action)
    {
        action();
        Save();
        Draw();
        RefreshMini();
        if (stage && overlay.Children.Count > 0)
        {
            if (sideName == "cc")
                Sheet("电影字幕", SubtitleSettings(), "cc");
            else
                Sheet("画面设置", Appearance(), "art");
        }
    }
    FrameworkElement SubtitleSettings()
    {
        var items = Stack();
        if (loaded && currentTrack != null)
        {
            var subs = currentTrack.Subtitles(engine.FileName);
            if (subs.Length > 0)
                items.Children.Add(Setting("本章字幕", Pick(subs.Select(p => Path.GetFileName(p)!).ToArray(), Array.IndexOf(subs, subFile), i => SetOption(() => LoadSub(subs[i])))));
        }
        string[] colors = ["#FFFFFF", "#FFECB4", "#FFE0ED", "#CBEEFF"];
        var fonts = Fonts.SystemFontFamilies.Select(f => f.Source).Append(data.Font).Distinct().Order().ToArray();
        items.Children.Add(Stack(Setting("电影字幕", Choice(data.Captions ? "已开启" : "已关闭", () => SetOption(() => data.Captions = !data.Captions), data.Captions)),
            Setting("字体", Pick(fonts, Array.IndexOf(fonts, data.Font), i => SetOption(() => data.Font = fonts[i]))),
            Setting("颜色", Pick(["白色", "暖黄", "浅粉", "浅蓝"], Array.IndexOf(colors, data.Ink), i => SetOption(() => data.Ink = colors[i]))),
            Adjust("字号", data.Size, 14, 58, v => data.Size = v), Adjust("底部距离 %", data.Bottom, 3, 80, v => data.Bottom = v),
            Adjust("底色浓度 %", data.Shade, 0, 100, v => data.Shade = v), Adjust("阴影", data.Shadow, 0, 20, v => data.Shadow = v),
            Adjust("描边", data.Outline, 0, 3, v => data.Outline = v, .5), Adjust("延迟（秒）", data.Offset, -10, 10, v => data.Offset = v, .1),
            Para("字幕偏早时增加延迟，偏晚时减少延迟。", 13)));
        return items;
    }
    FrameworkElement Appearance()
    {
        string[] tones = ["#ED506C", "#EF986F", "#CA8EDC", "#6DBFBA"];
        var s = Stack(Setting("图片适配", Pick(["自动适配", "显示完整图片", "铺满画面"], data.Fit, i => SetOption(() => data.Fit = i))),
            Adjust("图片亮度 %", data.Light, 15, 100, v => data.Light = v), Adjust("背景模糊", data.Blur, 0, 60, v => data.Blur = v));
        if (!stage)
            s.Children.Add(Stack(Setting("主题色", Pick(["蔷薇红", "琥珀橙", "丁香紫", "孔雀绿"], Array.IndexOf(tones, data.Accent), i => SetOption(() => Pink = data.Accent = tones[i]))),
            Setting("封面大小", Pick(["较大", "适中", "较小", "紧凑"], data.Columns - 3, i => SetOption(() => data.Columns = i + 3)))));
        if (stage && active is Work w && currentGroup?.Video != true)
        {
            var pics = Flow();
            foreach (var path in w.Pictures)
            {
                var pic = Picture(path, 260);
                pic.Width = 146;
                pic.Height = 85;
                pics.Children.Add(B(pic, () => SetOption(() => data.For(w).Picture = Path.GetRelativePath(w.Folder, path)), path == data.Background(w) ? Pink : Soft).Margin(0, 0, 8, 8));
            }
            s.Children.Add(Heading("本作背景", B("恢复默认", () => SetOption(() => data.For(w).Picture = ""))));
            s.Children.Add(pics);
        }
        return s;
    }
    const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    bool AutoStart()
    {
        if (App.Test)
            return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(runKey);
            return key?.GetValue("asmr_player") as string == "\"" + Environment.ProcessPath + "\"";
        }
        catch { return false; }
    }
    void SwitchLaunch()
    {
        if (App.Test)
            return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(runKey);
            if (AutoStart())
                key.DeleteValue("asmr_player", false);
            else
                key.SetValue("asmr_player", "\"" + Environment.ProcessPath + "\"");
            Draw();
        }
        catch (Exception ex) { Notify(ex.Message); }
    }
    FrameworkElement SettingsPage()
    {
        string[] sections = ["常规与作品库", "播放", "字幕", "外观", "迷你播放器", "快捷键", "数据管理"];
        var menu = Stack();
        for (int i = 0; i < sections.Length; i++)
        {
            int j = i;
            var btn = Choice(sections[j], () => { tab = j; Draw(false); }, i == tab);
            btn.Width = 164;
            btn.HorizontalContentAlignment = HorizontalAlignment.Left;
            menu.Children.Add(btn);
        }
        var body = Stack(T(sections[tab], 19, White, true).Margin(0, 0, 0, 15));
        switch (tab)
        {
            case 0:
                body.Children.Add(Setting("登录 Windows 后启动", Choice(AutoStart() ? "已开启" : "已关闭", SwitchLaunch, AutoStart())));
                body.Children.Add(Para("启动时自动扫描。只读取下列文件夹中的标准作品，不会移动、重命名或删除文件。").Margin(0, 12, 0, 12));
                foreach (var path in data.Roots)
                {
                    body.Children.Add(Line(Para(path, 14, White), B("移除", () =>
                    {
                        if (scanning)
                        {
                            Notify("请等待本次扫描完成");
                            return;
                        }
                        if (MessageBox.Show(this, "从作品库移除这个目录？文件和个人记录会保留。\n" + path, "移除目录", MessageBoxButton.OKCancel) != MessageBoxResult.OK)
                            return;
                        data.Roots.Remove(path);
                        Save();
                        _ = Scan();
                    })));
                }
                body.Children.Add(Flow(Primary("＋ 添加目录", AddRoot), B("重新扫描", () => _ = Scan()).Margin(12), B("目录示例", Help)).Margin(0, 15));
                if (issues.Count > 0)
                {
                    body.Children.Add(Heading($"扫描提示   {issues.Count}"));
                    foreach (var item in issues.Take(200))
                        body.Children.Add(Para(item, 13).Margin(0, 0, 0, 5));
                }
                break;
            case 1:
                string[] formats = ["WAV", "FLAC", "M4A", "MP3"];
                int[] step = [5, 10, 30];
                var devices = engine.Player.AudioOutputDeviceEnum.ToArray();
                string[] names = ["系统默认", .. devices.Select(d => d.Description ?? "音频设备")];
                string[] ids = ["", .. devices.Select(d => d.DeviceIdentifier ?? "")];
                body.Children.Add(Stack(Setting("首选音质", Pick(formats, Array.IndexOf(formats, data.Quality), i => Change(() => data.Quality = formats[i]))),
                    Setting("断点续播", Choice(data.Resume ? "已开启" : "已关闭", () => Change(() => data.Resume = !data.Resume), data.Resume)),
                    Setting("快进与快退", Pick(["5 秒", "10 秒", "30 秒"], Array.IndexOf(step, data.Seek), i => Change(() => data.Seek = step[i]))),
                    Setting("声音输出", Pick(names, Array.IndexOf(ids, data.Device), i => Change(() => { data.Device = ids[i]; engine.Player.SetOutputDevice(ids[i]); }))),
                    Para("同名音频合并为一章。首选格式不可用时自动尝试其他格式，作品单独设置的音质优先。")));
                break;
            case 2:
                body.Children.Add(SubtitleSettings());
                break;
            case 3:
                body.Children.Add(Appearance());
                break;
            case 4:
                body.Children.Add(Stack(Setting("默认布局", Pick(layouts, data.Mini, i => SetOption(() => data.Mini = i))),
                    Setting("窗口置顶", Choice(data.Pin ? "已开启" : "已关闭", () => SetOption(() => data.Pin = !data.Pin), data.Pin)),
                    Adjust("不透明度 %", data.Opacity, 20, 100, v => { data.Opacity = v; if (mini != null) mini.Opacity = v / 100; }),
                    Setting("小窗位置与大小", B("恢复默认", () => { HideMini(); data.Left = data.Top = -1; data.Width = 460; data.Height = 270; Save(); Notify("下次打开时生效"); }, Soft)),
                    Para("拖动空白区域移动，双击返回主窗口。穿透开关为 " + data.Keys["鼠标穿透"] + "。")));
                break;
            case 5:
                body.Children.Add(Para("点击按键后输入新的组合键，按 Esc 取消。仅鼠标穿透开关在小窗打开时全局生效。"));
                foreach (var entry in data.Keys)
                    body.Children.Add(Setting(entry.Key, B(recording == entry.Key ? "请按键…" : entry.Value, () => { recording = entry.Key; Draw(); Focus(); }, Soft)));
                body.Children.Add(B("恢复默认快捷键", () => Change(() => { recording = ""; data.Keys = Profile.DefaultKeys(); Register(); }), Soft));
                break;
            case 6:
                body.Children.Add(Stack(Para("备份包含目录位置、收藏、评分、个人标签、进度、历史和设置。音视频与图片请单独保管。"),
                    Flow(Primary("导出个人数据", Export), B("恢复备份", Restore, Soft).Margin(14)), Heading("本地索引"),
                    Para(App.Base), Flow(B("释放图片缓存", () => { Invalidate(); Notify("已释放图片缓存"); }, Soft), B("重新建立索引", () => _ = Scan(true), Soft).Margin(12))));
                break;
        }
        return Body(Heading("设置"), Line(menu, null, Box(body, Card, 25).Margin(18)));
    }
    string Backup() => JsonSerializer.Serialize(new { Format = "asmr_player/1", Profile = data }, new JsonSerializerOptions { WriteIndented = true });
    static Profile ParseBackup(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.GetProperty("Format").GetString() != "asmr_player/1")
            throw new InvalidDataException("备份版本不匹配");
        var d = doc.RootElement.GetProperty("Profile").Deserialize<Profile>()!;
        _ = Paint(d.Ink);
        _ = Paint(d.Accent);
        if (d.Font == null || d.Device == null || !d.Lists.ContainsKey("我的收藏") || d.Lists.Values.Any(v => v == null) || !d.Roots.All(Catalog.Local) ||
           d.Marks.Values.Any(m => m.State is < 0 or > 2 || m.Stars is < 0 or > 5 || m.Edits == null || m.Edits.Values.Any(v => v == null) || m.Tags == null || m.Tags.Any(v => v == null) || m.Positions == null || m.Positions.Values.Any(p => p.Time is < 0 or > 315360000)) ||
           d.Log.Any(l => l.Time < 0 || l.Id == null || l.Track == null) || d.Keys.Values.Any(string.IsNullOrEmpty) || d.Shade is < 0 or > 100 || d.Shadow is < 0 or > 20 || d.Outline is < 0 or > 3 || d.Bottom is < 0 or > 90 || d.Blur is < 0 or > 60 || d.Size is < 10 or > 100 || d.Width < 1 || d.Height < 1 || d.Volume is < 0 or > 100 || d.Opacity is < 20 or > 100 ||
           d.Light is < 0 or > 100 || d.Mini is < 0 or > 2 || d.Columns is < 3 or > 6 || !Profile.DefaultKeys().Keys.All(d.Keys.ContainsKey))
            throw new InvalidDataException("备份内容不完整或超出范围");
        return d;
    }
    void Export()
    {
        var dlg = new SaveFileDialog { Filter = "个人备份|*.json", FileName = $"asmr_player-{DateTime.Now:yyyyMMdd}.json" };
        if (dlg.ShowDialog(this) != true)
            return;
        try
        {
            Keep();
            File.WriteAllText(dlg.FileName, Backup());
            Notify("个人数据已导出");
        }
        catch (Exception e) { Notify(e.Message); }
    }
    void Restore()
    {
        if (scanning)
        {
            Notify("请等待扫描完成");
            return;
        }
        var dlg = new OpenFileDialog { Filter = "个人备份|*.json" };
        if (dlg.ShowDialog(this) != true)
            return;
        try
        {
            var profile = ParseBackup(File.ReadAllText(dlg.FileName));
            if (MessageBox.Show(this, "用备份替换当前个人数据和设置？恢复前会自动备份到本地数据目录。", "恢复个人数据", MessageBoxButton.OKCancel) != MessageBoxResult.OK)
                return;
            Keep();
            File.WriteAllText(Path.Combine(App.Base, $"before-{DateTime.Now:yyyyMMdd-HHmmss}.json"), Backup());
            Halt();
            data = profile;
            Pink = data.Accent;
            active = null;
            folder = "我的收藏";
            previous.Clear();
            ResetFilters();
            Save();
            _ = Scan(true);
        }
        catch (Exception e) { Notify("无法恢复 · " + e.Message); }
    }
}
