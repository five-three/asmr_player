using System.Windows.Controls.Primitives;
using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    FrameworkElement Categories()
    {
        string[] keys = ["声优", "社团", "系列", "作品标签", "个人标签"];
        var all = works;
        string key = keys[category];
        var body = Body(T("分类浏览", 28, White, true), Row(keys.Select((s, n) => Choice(s, () => { category = n; Draw(false); }, n == category)).ToArray()).Margin(0, 25, 0, 16));
        var counts = all.SelectMany(w => Values(w, key)).Where(s => s != "").GroupBy(s => s).ToDictionary(g => g.Key, g => g.Count());
        void Add(string s, IEnumerable<string> items)
        {
            var tiles = Flow();
            foreach (var name in items.Where(counts.ContainsKey).OrderByDescending(n => counts[n]))
            {
                var button = B(name + "    " + counts[name], () => Browse(key, name), Card);
                button.Padding = new Thickness(21, 15, 21, 15);
                tiles.Children.Add(button.Margin(0, 0, 12, 12));
            }
            if (tiles.Children.Count > 0)
            {
                if (s != "")
                    body.Children.Add(Heading(s));
                body.Children.Add(tiles);
            }
        }
        if (category == 3)
        {
            foreach (var (name, values) in taxonomy.Groups)
                Add(name, values);
        }
        else
            Add("", counts.Keys);
        if (counts.Count == 0)
            body.Children.Add(T("暂无数据", 14, Dim));
        return body;
    }
    void MakeFolder(Work? work)
    {
        string name = Prompt(this, "新建收藏夹");
        if (name == "")
            return;
        if (data.Lists.ContainsKey(name))
        {
            Notify("收藏夹已经存在");
            return;
        }
        data.Lists[name] = [];
        folder = name;
        if (work != null)
        {
            data.Lists[name].Add(work.Id);
            AddFavorite(work);
        }
        Save();
        Draw();
    }
    void AddFavorite(Work w)
    {
        var body = Stack();
        foreach (var (key, items) in data.Lists)
        {
            var added = items.Contains(w.Id);
            body.Children.Add(B((added ? "✓    " : "＋   ") + key, () =>
            {
                if (!items.Remove(w.Id))
                    items.Add(w.Id);
                Save();
                Draw();
                AddFavorite(w);
            }, added ? Pink : Card).Margin(0, 0, 0, 9));
        }
        body.Children.Add(B("新建并加入", () => MakeFolder(w), Soft));
        Sheet("添加到收藏夹", body);
    }
    FrameworkElement Favorites()
    {
        if (!data.Lists.ContainsKey(folder))
            folder = "我的收藏";
        var folders = Flow(data.Lists.Keys.Select(s => Choice(s + "   " + data.Lists[s].Count, () => { folder = s; Draw(false); }, s == folder)).ToArray());
        var body = Body(Line(T("收藏夹", 28, White, true), Primary("＋ 新建收藏夹", () => MakeFolder(null))), folders.Margin(0, 24, 0, 16));
        if (folder != "我的收藏")
        {
            body.Children.Add(Row(B("重命名", () =>
            {
                var name = Prompt(this, "重命名", folder);
                if (name != "" && !data.Lists.ContainsKey(name))
                    Change(() => { data.Lists[name] = data.Lists[folder]; data.Lists.Remove(folder); folder = name; });
            }), B("删除收藏夹", () =>
            {
                if (MessageBox.Show(this, "仅删除该收藏夹，不影响作品和其他收藏夹。", "确认删除", MessageBoxButton.OKCancel) == MessageBoxResult.OK)
                    Change(() => { data.Lists.Remove(folder); folder = "我的收藏"; });
            })).Margin(0, 0, 0, 15));
        }
        body.Children.Add(Cards(works.Where(w => data.Lists[folder].Contains(w.Id))));
        body.Children.Add(Para("在作品详情页点击「＋ 收藏夹」即可加入多个收藏夹。"));
        return body;
    }
    int logsShown = 60;
    FrameworkElement HistoryPage()
    {
        var body = Body(T("收听历史", 28, White, true));
        if (data.Log.Count == 0)
            body.Children.Add(T("播放后，收听记录会出现在这里。", 14, Dim).Margin(0, 28));
        var map = works.ToDictionary(w => w.Id);
        foreach (var g in data.Log.Take(logsShown).GroupBy(v => v.Date.Date == DateTime.Today ? "今天" : v.Date.Date == DateTime.Today.AddDays(-1) ? "昨天" : "更早"))
        {
            body.Children.Add(Heading(g.Key));
            foreach (var log in g)
            {
                var s = log.Date.ToString("MM-dd HH:mm") + "    ·    " + Duration(log.Time);
                body.Children.Add(map.TryGetValue(log.Id, out var w) ? WorkRow(w, log.Track, s) : Para(log.Id + "   ·   " + log.Track + "   " + s));
            }
        }
        if (data.Log.Count > logsShown)
            body.Children.Add(B("显示更多", () => { logsShown += 60; Draw(); }, Soft));
        return body;
    }
    double ListenTime(Work w) => data.Log.Where(l => l.Id == w.Id).Sum(l => l.Time);
    FrameworkElement Stats()
    {
        var all = works;
        var n = all.Count;
        var done = all.Count(w => data.For(w).State == 2);
        var days = data.Log.GroupBy(h => h.Date.Date).ToDictionary(g => g.Key, g => g.Sum(v => v.Time));
        var nums = new UniformGrid { Rows = 1 };
        foreach (var (label, num) in new[] { ("累计收听", Duration(data.Log.Sum(v => v.Time))), ("作品库总时长", Duration(all.Sum(w => w.Duration))), ("完成率", $"{100 * done / Math.Max(1, n)}%  ·  {done} / {n}"), ("活跃天数", days.Count + " 天") })
            nums.Children.Add(Box(Stack(T(label, 13, Dim), T(num, 21, White, true).Margin(0, 8))).Margin(0, 0, 12));
        var heat = new UniformGrid { Rows = 7, Columns = 26 };
        var today = DateTime.Today;
        for (int r = 0; r < 7; r++)
            for (int c = 0; c < 26; c++)
            {
                var d = today.AddDays(-181 + c * 7 + r);
                var v = days.GetValueOrDefault(d);
                heat.Children.Add(new Border { Background = Paint(v == 0 ? "#39333A" : Pink), Opacity = v == 0 ? .7 : Math.Min(1, .28 + v / 5400), CornerRadius = new(4), Height = 20, ToolTip = d.ToShortDateString() + "   " + Duration(v), Margin = new Thickness(3) });
            }
        var ranks = new UniformGrid { Rows = 1 };
        var totals = all.ToDictionary(w => w.Id, ListenTime);
        foreach (var kind in new[] { "声优", "作品", "作品标签" })
        {
            var list = Stack(T(kind == "作品标签" ? "偏好标签" : "常听" + kind, 17, White, true));
            var groups = all.SelectMany(w => (kind == "作品" ? new[] { w.Id } : Values(w, kind)).Select(s => (name: s, w))).GroupBy(e => e.name)
              .Select(g => (key: g.Key, sec: g.Sum(x => totals[x.w.Id]), work: g.First().w)).Where(a => a.sec > 0).OrderByDescending(a => a.sec).Take(10).ToList();
            foreach (var item in groups)
            {
                var row = Stack(Line(T(kind == "作品" ? item.work.Title : item.key), T(Duration(item.sec), 12, Dim)),
                    new ProgressBar { Height = 3, Background = Paint(Soft), Foreground = Paint(Pink), Maximum = groups[0].sec, Value = item.sec, BorderThickness = new(0) }.Margin(0, 6));
                var b = B(row, () => { if (kind == "作品") Details(item.work); else Browse(kind, item.key); });
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                list.Children.Add(b);
            }
            if (groups.Count == 0)
                list.Children.Add(T("暂无收听记录", 13, Dim).Margin(0, 14));
            ranks.Children.Add(Box(list).Margin(0, 0, 12));
        }
        return Body(T("收听统计", 28, White, true), nums.Margin(0, 24, 0, 20), Box(Stack(T("每日收听   ·   近 26 周", 17, White, true), heat.Margin(0, 14))).Margin(0, 0, 12, 18), ranks);
    }
}
