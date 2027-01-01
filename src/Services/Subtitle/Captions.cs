using System.Globalization;
using System.Net;
namespace Asmr;

public record Cue(double From, double To, string Text);
public static class Captions
{
    static double Time(string value)
    {
        var parts = value.Replace(',', '.').Split(':');
        if (parts.Length is < 2 or > 3)
            return -1;
        double t = 0;
        foreach (var s in parts)
        {
            if (!double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) || !double.IsFinite(n))
                return -1;
            t = t * 60 + n;
        }
        return t;
    }
    static string Clean(string s) => WebUtility.HtmlDecode(Regex.Replace(s, @"\{\\[^}]*\}|<[^>]*>", "").Replace(@"\N", "\n").Replace(@"\n", "\n")).Trim();
    public static List<Cue> Read(string path)
    {
        if (new FileInfo(path).Length > 12_000_000)
            throw new IOException("字幕文件过大");
        var raw = File.ReadAllText(path);
        if (raw.Contains('\ufffd'))
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            raw = File.ReadAllText(path, Encoding.GetEncoding(path.Contains(".ja.") ? 932 : 936));
        }
        return Parse(raw, Path.GetExtension(path).ToLowerInvariant());
    }
    public static List<Cue> Parse(string raw, string type)
    {
        List<Cue> cues = [];
        double delta = 0;
        var lines = raw.TrimStart('\ufeff').ReplaceLineEndings("\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var l = lines[i].Trim();
            if (type == ".lrc")
            {
                var off = Regex.Match(l, @"^\[offset:([+-]?\d+)\]", RegexOptions.IgnoreCase);
                if (off.Success && int.TryParse(off.Groups[1].Value, out int ms))
                    delta = ms / 1000d;
                var stamps = Regex.Matches(l, @"\[(\d+:\d+(?:[.,:]\d+)?)\]");
                if (stamps.Count == 0)
                    continue;
                var text = Clean(l[(stamps[^1].Index + stamps[^1].Length)..]);
                foreach (Match stamp in stamps)
                {
                    var t = Time(Regex.Replace(stamp.Groups[1].Value, @"^(\d+:\d+):", "$1."));
                    if (t >= 0)
                        cues.Add(new(t, double.PositiveInfinity, text));
                }
            }
            else if (type == ".ass")
            {
                if (!l.StartsWith("Dialogue:", StringComparison.OrdinalIgnoreCase))
                    continue;
                var f = l[9..].Split(',', 10);
                if (f.Length == 10)
                    cues.Add(new(Time(f[1].Trim()), Time(f[2].Trim()), Clean(f[9])));
            }
            else
            {
                var m = Regex.Match(l, @"^([\d:.,]+)\s*-->\s*([\d:.,]+)");
                if (!m.Success)
                    continue;
                var text = new List<string>();
                while (i + 1 < lines.Length && !string.IsNullOrWhiteSpace(lines[i + 1]) && !lines[i + 1].Contains("-->"))
                    text.Add(lines[++i]);
                cues.Add(new(Time(m.Groups[1].Value), Time(m.Groups[2].Value), Clean(string.Join("\n", text))));
            }
        }
        var sorted = cues.Where(c => c.From >= 0 && c.To > c.From).OrderBy(c => c.From).ToList();
        if (type == ".lrc")
        {
            sorted = sorted.GroupBy(c => c.From).Select(g => new Cue(g.Key + delta, 0, string.Join("\n", g.Select(c => c.Text)))).ToList();
            for (int k = 0; k < sorted.Count; k++)
                sorted[k] = sorted[k] with
                {
                    To = k + 1 < sorted.Count ? sorted[k + 1].From : double.PositiveInfinity
                };
        }
        return sorted.Where(c => c.Text != "").ToList();
    }
    public static int Locate(List<Cue> list, double t)
    {
        int l = 0, r = list.Count;
        while (l < r)
        {
            int mid = (l + r) / 2;
            if (list[mid].From <= t)
                l = mid + 1;
            else
                r = mid;
        }
        return l > 0 && list[l - 1].To > t ? l - 1 : -1;
    }
}
