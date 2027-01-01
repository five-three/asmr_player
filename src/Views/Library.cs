using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    readonly LibraryViewModel browse = new();

    void ResetFilters()
    {
        browse.ResetFilters();
        suppressSearch = true;
        search.Clear();
        suppressSearch = false;
    }

    void Browse(string key, string value)
    {
        ResetFilters();
        if (key == "作品标签")
            browse.Included.Add(value);
        else
            browse.Facets[key] = value;
        Go("作品库");
    }

    IEnumerable<string> Values(Work work, string kind) => LibraryViewModel.Values(work, kind, data);

    FrameworkElement LibraryPage()
    {
        var all = works;
        var r = browse.Results(all, search.Text, data, taxonomy);
        void Update()
        {
            browse.ResultCount = 30;
            Draw(false);
        }
        var body = Body(Line(T($"作品库   ·   {r.Count}", 27, White, true), Row(B("＋ 目录", AddRoot), B("重新扫描", () => _ = Scan()), B("随机一部", () => { if (r.Count > 0) Details(r[Random.Shared.Next(r.Count)]); }, Soft), B(browse.FilterOpen ? "收起筛选" : "组合筛选", () => { browse.FilterOpen = !browse.FilterOpen; Draw(); }, Soft).Margin(9))));
        if (issues.Count > 0)
            body.Children.Add(B($"扫描提示   ·   {issues.Count} 条", () => Sheet("扫描提示", Para(string.Join("\n\n", issues)))).Place(HorizontalAlignment.Left, VerticalAlignment.Center));
        var tools = Flow(Pick(["全部类型", "音声", "独立视频"], browse.MediaFilter, n => { browse.MediaFilter = n; Update(); }), Pick(["全部进度", .. states], browse.StateFilter, n => { browse.StateFilter = n; Update(); }), Pick(["全部字幕", "有字幕", "无字幕"], browse.SubFilter, n => { browse.SubFilter = n; Update(); }),
          Pick(["全部评分", "1 星以上", "2 星以上", "3 星以上", "4 星以上", "5 星"], browse.StarFilter, n => { browse.StarFilter = n; Update(); }),
          Pick(["全部格式", "WAV", "MP3", "FLAC", "M4A"], browse.FormatFilter, n => { browse.FormatFilter = n; Update(); }), Pick(["最近入库", "最高评分", "最近播放", "最长时长", "名称排序"], browse.Sort, n => { browse.Sort = n; Update(); }),
          B("清除筛选", () => { ResetFilters(); Draw(false); }), Glyph(browse.ListMode ? "\uE80A" : "\uE8FD", () => { browse.ListMode = !browse.ListMode; Draw(); }, "切换视图"));
        foreach (FrameworkElement x in tools.Children)
            x.Margin = new(0, 0, 8, 6);
        body.Children.Add(tools.Margin(0, 18, 0, 14));
        if (browse.FilterOpen)
        {
            var tags = Stack(Para("点击切换包含、排除或忽略。右键直接排除。").Margin(0, 0, 0, 12));
            var present = all.SelectMany(w => w.Tags).Distinct().ToHashSet();
            foreach (var cat in new[] { "声优", "社团", "系列", "个人标签" })
            {
                var vals = all.SelectMany(w => Values(w, cat)).Where(v => v != "").Distinct().Order().ToArray();
                if (vals.Length == 0)
                    continue;
                var selected = browse.Facets.TryGetValue(cat, out var selectedValue) ? Array.IndexOf(vals, selectedValue) + 1 : 0;
                var btn = Pick(["全部", .. vals], selected, n => { if (n == 0) browse.Facets.Remove(cat); else browse.Facets[cat] = vals[n - 1]; Update(); }, cat);
                tags.Children.Add(btn.Place(HorizontalAlignment.Left, VerticalAlignment.Center).Margin(0, 0, 0, 6));
            }
            foreach (var (k, list) in taxonomy.Groups)
            {
                var flow = Flow();
                foreach (var t in list.Where(present.Contains))
                {
                    var b = Choice((browse.Included.Contains(t) ? "✓ " : browse.Excluded.Contains(t) ? "− " : "") + t, () =>
                    {
                        if (browse.Included.Remove(t))
                            browse.Excluded.Add(t);
                        else if (!browse.Excluded.Remove(t))
                            browse.Included.Add(t);
                        Update();
                    }, browse.Included.Contains(t) || browse.Excluded.Contains(t));
                    b.PreviewMouseRightButtonDown += (_, e) => { e.Handled = true; browse.Included.Remove(t); if (!browse.Excluded.Add(t)) browse.Excluded.Remove(t); Update(); };
                    flow.Children.Add(b);
                }
                if (flow.Children.Count > 0)
                {
                    var tag = T(k, 13, Dim);
                    tag.Width = 78;
                    tags.Children.Add(Line(tag, null, flow));
                }
            }
            body.Children.Add(Box(tags).Margin(0, 0, 0, 17));
        }
        else if (browse.Included.Count + browse.Excluded.Count > 0 || browse.Facets.Count != 0)
            body.Children.Add(T(Join(string.Join("  ", browse.Facets.Values), string.Join("  ", browse.Included.Select(s => "✓ " + s)), string.Join("  ", browse.Excluded.Select(s => "− " + s))), 14, Pink).Margin(0, 0, 0, 14));
        if (browse.ListMode && r.Count > 0)
        {
            foreach (var w in r.Take(browse.ResultCount))
                body.Children.Add(WorkRow(w));
            if (r.Count > browse.ResultCount)
                body.Children.Add(B("显示更多", () => { browse.ResultCount += 30; Draw(); }, Soft));
        }
        else
            body.Children.Add(Cards(r));
        return body;
    }
}
