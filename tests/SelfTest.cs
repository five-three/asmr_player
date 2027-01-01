namespace Asmr;

public partial class Main
{
    public async Task RunTests(string folderPath)
    {
        bool Match(Work work) => browse.Results([work], search.Text, data, taxonomy).Count == 1;
        var log = Path.Combine(App.Base, "test.txt");
        File.WriteAllText(log, "asmr_player Windows x64\n");
        void Check(bool good, string what)
        {
            if (!good)
                throw new Exception(what + " · " + toast.Text + " " + engine.Player.State);
            File.AppendAllText(log, "OK   " + what + "\n");
        }
        bool SideClick(MouseButton button = MouseButton.XButton1)
        {
            var e = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button) { RoutedEvent = Mouse.PreviewMouseDownEvent };
            (overlay.Children.Count > 0 ? overlay : content).RaiseEvent(e);
            return e.Handled;
        }
        async Task Wait(Func<bool> ready, string what)
        {
            for (int j = 0; j < 100 && !ready(); j++)
                await Task.Delay(70);
            Check(ready(), what);
        }
        async Task Snapshot(string name)
        {
            await Task.Delay(280);
            UpdateLayout();
            var shot = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            shot.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(shot));
            using var file = File.Create(Path.Combine(App.Base, name + ".png"));
            encoder.Save(file);
        }
        try
        {
            Width = 1220;
            Height = 790;
            using (var real = new Engine())
            {
                real.Player.Volume = 0;
                var outputs = real.Player.AudioOutputDeviceEnum.ToArray();
                Check(real.Player.State == LibVLCSharp.Shared.VLCState.NothingSpecial, "系统音频输出初始化，枚举设备 " + outputs.Length + " 个");
            }
            data = new Profile();
            library = [];
            active = null;
            Draw();
            await Snapshot("first");
            data.Roots.Add(Path.GetFullPath(Path.Combine(folderPath, "library")));
            await Scan();
            Check(works.Count == 3 && issues.Count == 0, "目录扫描 " + string.Join(" ", issues));
            var w = works.Single(w => w.Id == "LOCAL-0001");
            var track = w.Groups[0].Tracks[0];
            var film = works.Single(x => x.Id == "RJ00000003");
            Check(film.Video && w.Version("audio/bonus").Tracks.Count == 2, "独立视频和附属特典");
            var offline = new Catalog(store, taxonomy).Scan([Path.Combine(App.Base, "missing-disk")], [], null);
            Check(offline.Count == 0, "缺失目录不影响程序运行");
            var source = new Catalog(store, taxonomy).Scan(data.Roots.ToArray(), [], null);
            Check(source.Count == 3, "使用缓存再次扫描");
            Check(w.Groups.Count == 3 && w.Groups[0].Tracks.Count == 2 && track.Files.Count == 2 && track.Seconds > 11, "同章格式合并、时长和版本");
            Check(w.Tags.Contains("女仆") && w.Cast[0] == "Aki", "元数据与别名");
            Check(track.Subs.Count == 3 && track.Subs.All(s => Captions.Read(s).Count > 0), "VTT 和 SRT");
            Check(Path.GetRelativePath(w.Folder, track.Files[1]) == @"backup\mp3\01 - Rain.mp3"
                && track.Subtitles(track.Files[0]).Length == 2 && track.Subtitles(track.Files[1]).Length == 3, "跨目录配对及格式专属字幕隔离");
            var moon = works.Single(x => x.Id == "LOCAL-0002");
            Check(moon.Groups.Count == 2 && moon.Groups[0].Tracks[0].Files.Count == 2 && moon.Groups[0].Tracks[1].Format == "MP3", "兼容旧版同目录备份与纯 MP3 章节");
            Check(moon.Version("audio/alternate").Tracks.Single().Files.Count == 2, "其他版本独立匹配备份");
            Check(Captions.Read(w.Groups[0].Tracks[1].Subs.Single()).Count == 1, "LRC");
            dismiss.Stop();
            ((Border)toast.Tag).Visibility = Visibility.Collapsed;
            await Snapshot("home");
            foreach (var p in pages)
            {
                Go(p);
                UpdateLayout();
            }
            for (tab = 0; tab < 7; tab++)
            {
                Draw();
                UpdateLayout();
            }
            tab = 0;
            Go("作品库");
            search.Text = "Aki";
            Check(Match(w) && !Match(works.First(x => x != w)), "声优搜索");
            browse.Facets["声优"] = "Aki";
            browse.Facets["社团"] = "Nightfall";
            browse.Included.Add("女仆");
            Check(Match(w), "多条件组合筛选");
            browse.Excluded.Add("女仆");
            Check(!Match(w), "标签排除");
            browse.Excluded.Clear();
            Details(w);
            await Snapshot("detail");
            Check(!SideClick(MouseButton.XButton2) && page == "详情", "另一侧键不触发返回");
            Check(SideClick() && page == "作品库" && search.Text == "Aki", "鼠标后退键从详情返回并恢复搜索");
            ResetFilters();
            ToggleFavorite(w);
            data.For(w).Edits["系列"] = "测试系列";
            data.For(w).Stars = 4.5;
            data.For(w).Tags.Add("雨夜");
            Save();
            await Scan(true);
            w = works.Single(x => x.Id == w.Id);
            var restored = new Store(App.Base).Read<Profile>("profile");
            Check(restored.Fav(w) && restored.For(w).Stars == 4.5 && restored.For(w).Tags.Contains("雨夜"), "重建后从 SQLite 读取个人记录");
            Check(w.Series == "测试系列" && sourceInfo[w.Id].Series == "", "本机资料修订与源文件分离");
            Check(ParseBackup(Backup()).Fav(w), "个人数据备份往返");
            Go("首页");
            dismiss.Stop();
            ((Border)toast.Tag).Visibility = Visibility.Collapsed;
            Start(w);
            await Wait(() => !opening && playing && position > .1, "WAV 播放与计时");
            Check(engine.FileName.EndsWith(".wav") && cues.Count == 2, "WAV 首选和中文字幕");
            Toggle();
            Seek(2.5);
            await Task.Delay(250);
            Check(!playing && data.For(w).At("audio/main").Time == 2.5, "暂停与定位");
            Go("作品库");
            await Snapshot("library");
            data.Outline = 1;
            stage = true;
            Draw();
            await Snapshot("stage");
            Lyrics();
            UpdateLayout();
            Back();
            Queue();
            UpdateLayout();
            Check(SideClick() && overlay.Children.Count == 0 && stage, "鼠标后退键优先关闭播放列表");
            Check(SideClick() && !stage && page == "作品库" && loaded && !playing && position >= 2.4, "鼠标后退键退出沉浸模式并保留暂停进度");
            ToggleMini();
            for (int i = 0; i < 3; i++)
            {
                data.Mini = i;
                RefreshMini();
                mini!.UpdateLayout();
            }
            HideMini();
            Check(!playing && data.Log.Count == 1, "小窗三种布局及暂停保持");
            data.For(w).Quality = "MP3";
            Reload();
            await Wait(() => !opening && engine.FileName.EndsWith(".mp3"), "切换 MP3");
            Check(cues.Count == 1 && cues[0].Text == "Backup", "切换后优先采用 MP3 专属字幕");
            Check(!playing && data.Log.Count == 1 && position >= 2.4, "切换格式保留进度与记录");
            Halt();
            Start(w);
            await Wait(() => !opening && position >= 2.4, "续播");
            Halt();
            data.For(w).Quality = "WAV";
            var media = w.Groups[0].Tracks[0].Files;
            var original = media[0];
            media[0] = Path.Combine(App.Base, "missing.wav");
            try
            {
                Start(w, "audio/main", 1);
                await Wait(() => !opening && playing && engine.FileName == media[1] && position > 0, "WAV 缺失时自动回退到备份 MP3");
            }
            finally { media[0] = original; }
            Next(1);
            await Wait(() => currentTrack?.Number == 2 && !opening, "下一章");
            await Wait(() => !loaded && data.For(w).State == 2, "末章自然停止");
            Start(w, "video/main", 1);
            stage = true;
            Draw();
            await Wait(() => frame != null && position > 0, "视频解码");
            Check(cues.Count == 1 && cues[0].Text == "Film", "ASS 电影字幕");
            await Snapshot("video");
            Halt();
            film = works.Single(x => x.Id == "RJ00000003");
            Start(film);
            await Wait(() => frame != null && position > 0, "独立 AVI 视频播放");
            Halt();
            Start(w, "audio/bonus", 1);
            await Wait(() => playing && position > 0, "FLAC 播放");
            Next(1);
            await Wait(() => playing && position > 0 && engine.FileName.EndsWith(".m4a"), "M4A 播放");
            Halt();
            data.Loop = true;
            Start(w, "audio/main", 2);
            await Wait(() => currentTrack?.Number == 1 && !opening, "作品内循环");
            Halt();
            Go("历史");
            UpdateLayout();
            Go("统计");
            UpdateLayout();
            Check(data.Log.Sum(l => l.Time) > 0, "历史及统计");
            Save();
            var disk = data.Roots.Single();
            var offlineStore = new Store(App.Base);
            var old = offlineStore.Read<List<Work>>("works");
            var ghost = old[0];
            ghost.Folder = Path.Combine(App.Base, "unmounted", ghost.Id);
            var disconnected = new Catalog(store, taxonomy).Scan([Path.Combine(App.Base, "unmounted")], old);
            Check(disconnected.Single().Missing, "离线磁盘暂时保留索引");
            var connected = new Catalog(store, taxonomy).Scan([disk], disconnected);
            Check(connected.Count == 3 && connected.All(item => !item.Missing) && offlineStore.Read<Profile>("profile").Fav(w), "重新挂载后恢复作品和收藏");
            File.AppendAllText(log, "PASS\n");
            Close();
        }
        catch (Exception ex)
        {
            File.AppendAllText(log, ex.ToString());
            Application.Current.Shutdown(1);
        }
    }
}
