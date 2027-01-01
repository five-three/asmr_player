using static Asmr.UI;
using static Asmr.Util;
using VState = LibVLCSharp.Shared.VLCState;

namespace Asmr;

public partial class Main
{
    Work? active;
    Track? currentTrack;
    Group? currentGroup;
    Listen? session;
    BitmapSource? frame;
    Image? videoView, miniVideo;
    bool loaded, playing, stage, updating, opening;
    List<Cue> cues = [];
    string subFile = "", sideName = "";
    readonly List<Slider> sliders = [];
    readonly List<TextBlock> times = [], playIcons = [];
    readonly List<Button> cueButtons = [];
    readonly List<TextBlock> movieLines = [];
    Grid? cinema;
    FrameworkElement? topControls, bottomControls;
    double position, max, requested;
    DateTime wake, lastTick = DateTime.Now, lastSave = DateTime.Now, seekAt;
    int cueIndex = -1;
    Queue<string> fallback = new();
    void Keep()
    {
        if (active == null || currentTrack == null || currentGroup == null || !loaded)
            return;
        var m = data.For(active);
        var pos = m.At(currentGroup.Key);
        pos.Number = currentTrack.Number;
        pos.Time = position;
        m.Group = currentGroup.Key;
    }
    void Halt()
    {
        if (restoreFull)
            Full();
        Keep();
        loaded = false;
        opening = playing = false;
        engine.Stop();
        session = null;
        position = max = 0;
        currentTrack = null;
        currentGroup = null;
        cues.Clear();
        subFile = "";
        HideMini();
        stage = false;
        overlay.Children.Clear();
        sideName = "";
    }
    void Start(Work w, string? key = null, int? number = null, bool force = false)
    {
        Keep();
        var keepPaused = force && loaded && !playing;
        var m = data.For(w);
        var g = w.Version(key ?? m.Group);
        var pos = m.At(g.Key);
        var resume = force || number == null && data.Resume && m.State != 2;
        var tr = g.Tracks.FirstOrDefault(t => t.Number == (number ?? (resume ? pos.Number : 0))) ?? g.Tracks[0];
        string pref = m.Quality == "" ? data.Quality : m.Quality;
        var paths = tr.Files.Where(File.Exists).OrderByDescending(f => string.Equals("." + pref, Path.GetExtension(f), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (paths.Length == 0)
        {
            Notify("章节文件不可用，请检查磁盘或重新扫描。");
            return;
        }
        if (!force || active?.Id != w.Id || currentGroup?.Key != g.Key || currentTrack?.Number != tr.Number)
            session = null;
        active = w;
        data.Current = w.Id;
        currentGroup = g;
        currentTrack = tr;
        m.Group = g.Key;
        max = tr.Seconds;
        requested = resume && tr.Number == pos.Number && (max == 0 || pos.Time < max - .4) ? pos.Time : 0;
        position = requested;
        loaded = true;
        playing = !keepPaused;
        opening = true;
        fallback = new(paths);
        cueIndex = -1;
        overlay.Children.Clear();
        sideName = "";
        if (detail == w)
            version = g.Key;
        OpenCandidate();
        if (loaded)
        {
            Keep();
            Draw();
            RefreshMini();
            Wake();
        }
    }
    void Reload()
    {
        if (active != null && currentTrack != null)
            Start(active, currentGroup!.Key, currentTrack.Number, true);
    }
    void OpenCandidate()
    {
        var file = fallback.Dequeue();
        opening = true;
        var subs = currentTrack!.Subtitles(file);
        LoadSub(subs.FirstOrDefault() ?? "");
        try
        {
            ApplyVolume();
            engine.Open(file, currentGroup!.Video);
        }
        catch (Exception ex) { Notify(ex.Message); TryFallback(); }
    }
    void LoadSub(string f)
    {
        subFile = f;
        cueIndex = -1;
        try
        {
            cues = f == "" ? [] : Captions.Read(f);
        }
        catch (Exception ex) { cues = []; Notify("字幕不可用 · " + ex.Message); }
    }
    void TryFallback()
    {
        if (!loaded || closing)
            return;
        if (fallback.Count > 0)
        {
            Notify("正在尝试备用格式");
            OpenCandidate();
            return;
        }
        Halt();
        Draw();
        Notify("播放失败，请检查文件是否损坏。");
    }
    void Ready()
    {
        if (!loaded || closing)
            return;
        var player = engine.Player;
        if (opening)
        {
            opening = false;
            if (requested > 0)
            {
                player.Time = (long)(requested * 1000);
                seekAt = DateTime.Now;
            }
            if (!string.IsNullOrEmpty(data.Device))
                player.SetOutputDevice(data.Device);
            if (!playing)
                player.SetPause(true);
            var m = data.For(active!);
            m.State = 1;
            m.Last = DateTime.Now;
            if (session == null)
            {
                session = new Listen { Id = active!.Id, Date = DateTime.Now, Track = Join(currentGroup!.Name, currentTrack!.Name) };
                data.Log.Insert(0, session);
            }
            Save();
        }
        ApplyVolume();
    }
    void ApplyVolume()
    {
        engine.Player.Volume = data.Muted ? 0 : (int)data.Volume;
    }
    void Toggle()
    {
        if (active == null)
        {
            Notify("请先选择一部作品");
            return;
        }
        if (!loaded)
        {
            Start(active);
            return;
        }
        playing = !playing;
        engine.Player.SetPause(!playing);
        Keep();
        Save();
        RefreshTransport();
        Wake();
        if (!stage && page == "详情")
            Draw();
        if (sideName == "章节")
        {
            Back();
            Queue();
        }
    }
    void End()
    {
        if (loaded && !closing)
            Next(1, true);
    }
    void Next(int step, bool natural = false)
    {
        if (active == null)
            return;
        if (!loaded)
        {
            Start(active);
            return;
        }
        var tracks = currentGroup!.Tracks;
        int n = tracks.IndexOf(currentTrack!) + step;
        if (n < 0)
        {
            Seek(0);
            return;
        }
        if (n >= tracks.Count)
        {
            if (data.Loop)
                n = 0;
            else
            {
                if (natural)
                {
                    position = max;
                    Keep();
                    playing = false;
                    loaded = false;
                    session = null;
                    data.For(active).State = 2;
                    engine.Stop();
                    Save();
                    Draw();
                    RefreshMini();
                    Wake();
                    Notify("已播完当前作品");
                }
                else
                    Notify("已经是最后一章");
                return;
            }
        }
        Start(active, currentGroup.Key, tracks[n].Number);
    }
    void Seek(double t)
    {
        if (active == null)
            return;
        if (!loaded)
        {
            Start(active, currentGroup?.Key, currentTrack?.Number);
            if (!loaded)
                return;
        }
        position = Math.Clamp(t, 0, max > 0 ? max : Math.Max(t, 0));
        requested = position;
        seekAt = DateTime.Now;
        if (!opening)
            engine.Player.Time = (long)(position * 1000);
        Keep();
        RefreshTransport();
        Wake();
    }
    void Tick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        if (loaded && playing && !opening && engine.Player.State == VState.Playing)
        {
            var sec = engine.Player.Time / 1000d;
            if (sec >= 0 && (now - seekAt).TotalMilliseconds > 450)
                position = sec;
            if (engine.Player.Length > 0)
                currentTrack!.Seconds = max = engine.Player.Length / 1000d;
            if (session != null && session.Date.Date != now.Date)
            {
                session = new Listen { Id = session.Id, Date = now, Track = session.Track };
                data.Log.Insert(0, session);
            }
            if (session != null)
                session.Time += Math.Clamp((now - lastTick).TotalSeconds, 0, 1);
            if ((now - lastSave).TotalSeconds > 5)
            {
                Keep();
                Save();
                lastSave = now;
            }
        }
        lastTick = now;
        RefreshTransport();
        if (playing && (now - wake).TotalSeconds >= 3 && overlay.Children.Count == 0 && Mouse.LeftButton == MouseButtonState.Released)
        {
            if (stage && topControls != null && bottomControls != null)
                topControls.Visibility = bottomControls.Visibility = Visibility.Hidden;
            if (mini != null && data.Mini == 0 && miniChrome != null)
                miniChrome.Visibility = Visibility.Hidden;
        }
    }
    void Wake()
    {
        wake = DateTime.Now;
        if (topControls != null && bottomControls != null)
            topControls.Visibility = bottomControls.Visibility = Visibility.Visible;
        if (miniChrome != null)
            miniChrome.Visibility = Visibility.Visible;
    }
}
