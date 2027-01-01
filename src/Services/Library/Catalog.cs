using Microsoft.Data.Sqlite;
using static Asmr.Util;

namespace Asmr;

public sealed class Catalog(Store store, Taxonomy tags)
{
    public readonly List<string> Issues = [];
    static readonly string[] audio = [".wav", ".flac", ".m4a", ".mp3"], video = [".mp4", ".avi", ".mkv", ".webm"], captions = [".vtt", ".srt", ".lrc", ".ass"];
    static string Ext(string f) => Path.GetExtension(f).ToLowerInvariant();
    static bool Picture(string f) => Ext(f) is ".png" or ".jpg" or ".jpeg" or ".webp";
    static bool Regular(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
    public static bool Local(string dir) => Path.IsPathFullyQualified(dir) && !dir.StartsWith(@"\\") && !dir.StartsWith("//") && new DriveInfo(Path.GetPathRoot(dir)!).DriveType != DriveType.Network;
    static double DurationOf(string file, SqliteConnection db)
    {
        var info = new FileInfo(file);
        var stamp = info.LastWriteTimeUtc.Ticks ^ info.Length;
        using var q = db.CreateCommand();
        q.CommandText = "SELECT seconds FROM durations WHERE name=$f AND stamp=$s";
        q.Parameters.AddWithValue("$f", file);
        q.Parameters.AddWithValue("$s", stamp);
        if (q.ExecuteScalar() is double cached)
            return cached;
        try
        {
            using var tag = TagLib.File.Create(file, TagLib.ReadStyle.Average);
            var seconds = tag.Properties.Duration.TotalSeconds;
            if (seconds <= 0)
                return 0;
            q.CommandText = "INSERT OR REPLACE INTO durations VALUES($f,$s,$d)";
            q.Parameters.AddWithValue("$d", seconds);
            q.ExecuteNonQuery();
            return seconds;
        }
        catch { return 0; }
    }
    public List<Work> Scan(string[] roots, List<Work> old, Action<string>? progress = null, CancellationToken token = default)
    {
        Issues.Clear();
        var result = new Dictionary<string, Work>();
        var prior = old.ToDictionary(w => w.Id);
        using var db = store.Open();
        foreach (var root in roots)
        {
            string[] folders;
            try
            {
                if (!Local(root) || !Regular(root))
                    throw new IOException("目录不可用或不是本地目录");
                folders = Directory.GetDirectories(root);
            }
            catch (Exception ex)
            {
                Issues.Add(root + " · " + ex.Message);
                foreach (var w in old.Where(w => string.Equals(Path.GetDirectoryName(w.Folder), Path.TrimEndingDirectorySeparator(root), StringComparison.OrdinalIgnoreCase)))
                {
                    w.Missing = true;
                    result.TryAdd(w.Id, w);
                }
                continue;
            }
            foreach (var folder in folders)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var name = Path.GetFileName(folder);
                    var m = Regex.Match(name, @"^(RJ\d+|LOCAL-\d+)(?: - (.+))?$", RegexOptions.IgnoreCase);
                    if (!m.Success || !Regular(folder))
                    {
                        Issues.Add(folder + " · 目录名不符合规范或为链接");
                        continue;
                    }
                    var id = m.Groups[1].Value.ToUpperInvariant();
                    progress?.Invoke(id);
                    var w = new Work { Id = id, Folder = folder, Title = m.Groups[2].Value, Added = prior.GetValueOrDefault(id)?.Added ?? Directory.GetCreationTimeUtc(folder).Ticks };
                    ReadInfo(w);
                    foreach (var kind in new[] { "audio", "video" })
                    {
                        var dir = Path.Combine(folder, kind);
                        if (!Directory.Exists(dir) || !Regular(dir))
                            continue;
                        foreach (var part in Directory.GetDirectories(dir).Where(Regular).OrderBy(f => Path.GetFileName(f).ToLowerInvariant() switch { "main" => 0, "bonus" => 2, _ => 1 }).ThenBy(Natural))
                        {
                            try
                            {
                                var g = GroupOf(folder, part, kind, db);
                                if (g.Tracks.Count > 0)
                                    w.Groups.Add(g);
                            }
                            catch (Exception ex) { Issues.Add(part + " · " + ex.Message); }
                        }
                    }
                    if (w.Groups.Count == 0)
                    {
                        Issues.Add(folder + " · 没有符合规范的音视频章节");
                        continue;
                    }
                    w.Groups = w.Groups.OrderBy(g => g.Key.EndsWith("/main") ? 0 : g.Key.EndsWith("/bonus") ? 2 : 1).ToList();
                    if (result.TryGetValue(id, out var dup) && !dup.Missing)
                    {
                        Issues.Add($"编号重复：{dup.Folder} 和 {folder}");
                        if (prior.GetValueOrDefault(id)?.Folder != folder)
                            continue;
                    }
                    result[id] = w;
                }
                catch (Exception ex) { Issues.Add(folder + " · " + ex.Message); }
            }
        }
        return result.Values.OrderByDescending(w => w.Added).ToList();
    }
    void ReadInfo(Work w)
    {
        var file = Path.Combine(w.Folder, "work.json");
        if (File.Exists(file) && Regular(file))
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(file));
                var root = doc.RootElement;
                string Get(string k) => root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : "";
                string[] Many(string k) => root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x != "").Distinct().ToArray() : [];
                w.Original = Get("originalTitle");
                w.Title = new[] { Get("title"), w.Original, w.Title }.FirstOrDefault(x => x != "") ?? w.Id;
                w.Cast = Many("voiceActors");
                w.Description = Get("description");
                w.Circle = Get("circle");
                w.Series = Get("series");
                List<string> labels = [];
                foreach (var label in Many("tags"))
                {
                    if (tags.Alias.TryGetValue(Norm(label), out var canonical))
                        labels.Add(canonical);
                    else
                        Issues.Add(file + " · 未收录标签 " + label);
                }
                w.Tags = labels.Distinct().ToArray();
            }
            catch (Exception ex) { Issues.Add(file + " · " + ex.Message); }
        if (w.Title == "")
            w.Title = w.Id;
        var pics = Directory.GetFiles(w.Folder).Where(Picture).Where(Regular).OrderBy(Natural).ToList();
        string Find(string key) => pics.FirstOrDefault(s => Path.GetFileNameWithoutExtension(s).Equals(key, StringComparison.OrdinalIgnoreCase)) ?? "";
        var path = Path.Combine(w.Folder, "images");
        if (Directory.Exists(path) && Regular(path))
            pics.AddRange(Directory.GetFiles(path).Where(Picture).Where(Regular).OrderBy(Natural));
        w.Pictures = pics;
        w.Cover = Find("cover");
        w.Back = Find("background");
        if (w.Back == "")
            w.Back = w.Cover != "" ? w.Cover : pics.FirstOrDefault() ?? "";
        if (w.Cover == "")
            w.Cover = w.Back;
    }
    // A backup supplements its existing group. It never creates another playlist.
    string[] Mp3Backup(string folder, string group)
    {
        var dir = folder;
        try
        {
            foreach (var part in group == "main" ? new[] { "backup", "mp3" } : new[] { "backup", "mp3", group })
            {
                dir = Path.Combine(dir, part);
                if (!Directory.Exists(dir) || !Regular(dir))
                    return [];
            }
            return Directory.GetFiles(dir).Where(Regular)
                .Where(f => Ext(f) == ".mp3" || captions.Contains(Ext(f)) && Path.GetFileName(f).Contains(".mp3.", StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }
        catch (Exception ex) { Issues.Add(dir + " · " + ex.Message); return []; }
    }
    Group GroupOf(string folder, string path, string kind, SqliteConnection db)
    {
        var group = Path.GetFileName(path).ToLowerInvariant();
        var g = new Group { Key = kind + "/" + group };
        var exts = kind == "audio" ? audio : video;
        var files = Directory.GetFiles(path).Where(Regular).ToList();
        if (kind == "audio")
        {
            var names = files.Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var backup = Mp3Backup(folder, group);
            // Keep existing in-group copies first when a library is only partly migrated.
            files.AddRange(backup.Where(f => names.Add(Path.GetFileName(f))));
        }
        var subs = files.Where(f => captions.Contains(Ext(f))).ToArray();
        foreach (var batch in files.Where(f => exts.Contains(Ext(f))).GroupBy(f => Path.GetFileNameWithoutExtension(f), StringComparer.OrdinalIgnoreCase))
        {
            var m = Regex.Match(batch.Key, @"^(\d+)(?:\s*[-.、_ ]\s*(.+))?$");
            if (!m.Success || !int.TryParse(m.Groups[1].Value, out var n) || n < 1 || g.Tracks.Any(t => t.Number == n))
            {
                Issues.Add(batch.First() + " · 无序号或同组序号冲突");
                continue;
            }
            bool Belongs(string file)
            {
                var name = Path.GetFileName(file);
                if (!name.StartsWith(batch.Key + ".", StringComparison.OrdinalIgnoreCase))
                    return false;
                // A format-specific subtitle stays specific even if its media file disappears.
                var suffix = name[batch.Key.Length..];
                var format = exts.FirstOrDefault(e => suffix.StartsWith(e + ".", StringComparison.OrdinalIgnoreCase));
                return format == null || batch.Any(f => Ext(f) == format);
            }
            var track = new Track
            {
                Number = n,
                Name = m.Groups[2].Success ? m.Groups[2].Value : batch.Key,
                Files = batch.OrderBy(f => Array.IndexOf(exts, Ext(f))).ToList(),
                Subs = subs.Where(Belongs).ToList()
            };
            track.Seconds = DurationOf(track.Files[0], db);
            g.Tracks.Add(track);
        }
        g.Tracks.Sort((a, b) => a.Number.CompareTo(b.Number));
        return g;
    }
}
