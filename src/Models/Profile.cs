namespace Asmr;

public class Progress
{
    public int Number { get; set; }
    public double Time { get; set; }
}
public class Mark
{
    public Dictionary<string, string> Edits { get; set; } = new();
    public double Stars { get; set; }
    public int State { get; set; }
    public List<string> Tags { get; set; } = [];
    public string Picture { get; set; } = "";
    public string Group { get; set; } = "";
    public string Quality { get; set; } = "";
    public DateTime Last { get; set; }
    public Dictionary<string, Progress> Positions { get; set; } = new();
    public Progress At(string key)
    {
        if (!Positions.TryGetValue(key, out var pos))
            Positions[key] = pos = new();
        return pos;
    }
}
public class Listen
{
    public string Id { get; set; } = "";
    public string Track { get; set; } = "";
    public DateTime Date { get; set; }
    public double Time { get; set; }
}
public class Profile
{
    public List<string> Roots { get; set; } = [];
    public Dictionary<string, Mark> Marks { get; set; } = new();
    public Dictionary<string, HashSet<string>> Lists { get; set; } = new() { { "我的收藏", [] } };
    public List<Listen> Log { get; set; } = [];
    public string Current { get; set; } = "";
    public double Volume { get; set; } = 55;
    public bool Loop { get; set; }
    public bool Muted { get; set; }
    public bool Resume { get; set; } = true;
    public string Quality { get; set; } = "WAV";
    public int Seek { get; set; } = 10;
    public string Device { get; set; } = "";
    public bool Captions { get; set; } = true;
    public double Size { get; set; } = 27;
    public double Offset { get; set; }
    public double Bottom { get; set; } = 23;
    public double Shade { get; set; } = 25;
    public double Shadow { get; set; } = 5;
    public double Outline { get; set; }
    public string Font { get; set; } = "Microsoft YaHei UI";
    public string Ink { get; set; } = "#FFFFFF";
    public string Accent { get; set; } = "#ED506C";
    public double Light { get; set; } = 95;
    public double Blur { get; set; } = 28;
    public int Fit { get; set; }
    public int Columns { get; set; } = 5;
    public int Mini { get; set; }
    public bool Pin { get; set; } = true;
    public double Opacity { get; set; } = 100;
    public double Left { get; set; } = -1;
    public double Top { get; set; } = -1;
    public double Width { get; set; } = 460;
    public double Height { get; set; } = 270;
    public Dictionary<string, string> Keys { get; set; } = DefaultKeys();
    public static Dictionary<string, string> DefaultKeys() => new()
    {
        ["播放或暂停"] = "Space",
        ["快退"] = "Left",
        ["快进"] = "Right",
        ["音量增加"] = "Up",
        ["音量降低"] = "Down",
        ["上一章"] = "Ctrl+Left",
        ["下一章"] = "Ctrl+Right",
        ["全屏"] = "F",
        ["静音"] = "M",
        ["显示字幕"] = "S",
        ["字幕列表"] = "L",
        ["播放列表"] = "P",
        ["收藏"] = "Ctrl+D",
        ["迷你播放器"] = "Ctrl+M",
        ["搜索"] = "Ctrl+F",
        ["鼠标穿透"] = "Ctrl+Alt+X"
    };
    public Mark For(Work w)
    {
        if (!Marks.TryGetValue(w.Id, out var m))
            Marks[w.Id] = m = new();
        return m;
    }
    public bool Fav(Work w) => Lists["我的收藏"].Contains(w.Id);
    public string Background(Work w)
    {
        var path = For(w).Picture;
        return w.Pictures.FirstOrDefault(p => Path.GetRelativePath(w.Folder, p) == path && File.Exists(p)) ?? w.Back;
    }
}
