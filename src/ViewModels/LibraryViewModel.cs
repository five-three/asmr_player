using static Asmr.Util;

namespace Asmr;

// Temporary browsing state is independent of window controls and saved preferences.
internal sealed class LibraryViewModel
{
    static readonly string[] Extensions = ["", ".wav", ".mp3", ".flac", ".m4a"];
    public Dictionary<string, string> Facets { get; } = new();
    public HashSet<string> Included { get; } = [];
    public HashSet<string> Excluded { get; } = [];
    public bool ListMode { get; set; }
    public bool FilterOpen { get; set; }
    public int StateFilter { get; set; }
    public int MediaFilter { get; set; }
    public int StarFilter { get; set; }
    public int SubFilter { get; set; }
    public int FormatFilter { get; set; }
    public int Sort { get; set; }
    public int ResultCount { get; set; } = 30;

    public void ResetFilters()
    {
        Included.Clear();
        Excluded.Clear();
        Facets.Clear();
        StateFilter = MediaFilter = StarFilter = SubFilter = FormatFilter = 0;
        ResultCount = 30;
    }

    public static IEnumerable<string> Values(Work w, string k, Profile data) => k switch { "声优" => w.Cast, "社团" => [w.Circle], "系列" => [w.Series], "作品标签" => w.Tags, _ => data.For(w).Tags };
    bool Matches(Work w, string q, Profile data, Taxonomy taxonomy)
    {
        var m = data.For(w);
        if (q != "" && !new[] { w.Id, w.Title, w.Original, w.Series, w.Circle }.Concat(w.Cast).Concat(m.Tags).Any(v => Norm(v).Contains(q)) &&
           !(taxonomy.Alias.TryGetValue(q, out var name) ? w.Tags.Contains(name) : w.Tags.Any(t => Norm(t).Contains(q))))
            return false;
        return Facets.All(p => Values(w, p.Key, data).Contains(p.Value)) && Included.All(w.Tags.Contains) && !Excluded.Any(w.Tags.Contains)
            && (StateFilter == 0 || m.State == StateFilter - 1) && (MediaFilter == 0 || w.Video == (MediaFilter == 2)) && (SubFilter == 0 || w.HasSubs == (SubFilter == 1))
            && m.Stars >= StarFilter && (FormatFilter == 0 || w.Groups.SelectMany(g => g.Tracks).SelectMany(t => t.Files).Any(f => Path.GetExtension(f).Equals(Extensions[FormatFilter], StringComparison.OrdinalIgnoreCase)));
    }

    public List<Work> Results(IEnumerable<Work> works, string text, Profile profile, Taxonomy taxonomy)
    {
        var query = Norm(text);
        var matches = works.Where(w => Matches(w, query, profile, taxonomy));
        var sorted = Sort switch
        {
            1 => matches.OrderByDescending(w => profile.For(w).Stars),
            2 => matches.OrderByDescending(w => profile.For(w).Last),
            3 => matches.OrderByDescending(w => w.Duration),
            4 => matches.OrderBy(w => w.Title),
            _ => matches
        };
        return sorted.ToList();
    }
}
