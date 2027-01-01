namespace Asmr;

public class Track
{
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public List<string> Files { get; set; } = [];
    public List<string> Subs { get; set; } = [];
    public double Seconds { get; set; }
    [JsonIgnore] public string Format => Path.GetExtension(Files[0]).TrimStart('.').ToUpperInvariant();
    public string[] Subtitles(string file) => Subs.Where(s =>
    {
        var b = Path.GetFileNameWithoutExtension(s);
        return !Files.Any(f => b.Equals(Path.GetFileName(f), StringComparison.OrdinalIgnoreCase) ||
           b.StartsWith(Path.GetFileName(f) + ".", StringComparison.OrdinalIgnoreCase)) ||
           b.Equals(Path.GetFileName(file), StringComparison.OrdinalIgnoreCase) ||
           b.StartsWith(Path.GetFileName(file) + ".", StringComparison.OrdinalIgnoreCase);
    }).OrderBy(s => s.Contains(".zh", StringComparison.OrdinalIgnoreCase) ? 0 : s.Contains(".ja.", StringComparison.OrdinalIgnoreCase) ? 2 : 1)
      .ThenByDescending(s => Path.GetFileName(s).StartsWith(Path.GetFileName(file) + ".", StringComparison.OrdinalIgnoreCase)).ToArray();
}
public class Group
{
    public string Key { get; set; } = "";
    public List<Track> Tracks { get; set; } = [];
    [JsonIgnore] public bool Video => Key.StartsWith("video/");
    [JsonIgnore] public string Name => (Video ? "视频" : "音频") + (Key.Split('/')[1] switch { "main" => "正篇", "bonus" => "特典", "no-se" => " · 无音效版", var s => " · " + s });
}
public class Work
{
    [JsonIgnore] public IEnumerable<string> Art => new[] { Back, Cover }.Concat(Pictures);
    public Work Copy() => (Work)MemberwiseClone();
    public string Id { get; set; } = "";
    public string Folder { get; set; } = "";
    public string Title { get; set; } = "";
    public string Original { get; set; } = "";
    public string Circle { get; set; } = "";
    public string Series { get; set; } = "";
    public string Description { get; set; } = "";
    public string[] Cast { get; set; } = [];
    public string[] Tags { get; set; } = [];
    public List<string> Pictures { get; set; } = [];
    public string Cover { get; set; } = "";
    public string Back { get; set; } = "";
    public List<Group> Groups { get; set; } = [];
    public long Added { get; set; }
    public bool Missing { get; set; }
    [JsonIgnore] public double Duration => Groups[0].Tracks.Sum(t => t.Seconds);
    [JsonIgnore] public string Voice => Cast.Length == 0 ? "未标注声优" : string.Join(" / ", Cast);
    [JsonIgnore] public bool HasSubs => Groups.Any(g => g.Tracks.Any(t => t.Subs.Count > 0));
    [JsonIgnore] public bool Video => Groups[0].Video;
    public Group Version(string? key) => Groups.FirstOrDefault(g => g.Key == key) ?? Groups[0];
}
