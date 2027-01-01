using static Asmr.UI;
using static Asmr.Util;

namespace Asmr;

public partial class Main
{
    Work[] random = [];
    FrameworkElement Home()
    {
        var all = works;
        if (all.Count == 0)
        {
            var intro = Stack(T("本地音声与视频   /   asmr_player", 14, "#FCC7B7", true),
                T(data.Roots.Count == 0 ? "从第一部作品开始" : "暂未找到可播放的作品", 36, White, true).Margin(0, 16),
                Para("选择存放作品的上层文件夹。\n播放器只读扫描，原文件保持不变。", 15, White).Margin(0, 14),
                Row(Primary("＋  选择作品库", AddRoot), B("管理目录   ›", () => { tab = 0; Go("设置"); }).Margin(12)).Margin(0, 26))
                .Place(HorizontalAlignment.Stretch, VerticalAlignment.Center).Margin(54, 56, 200);
            var localArt = Path.Combine(AppContext.BaseDirectory, "welcome.jpg");
            var hero = Hero(new Work { Back = File.Exists(localArt) ? localArt : "" }, intro, Math.Clamp(ActualWidth * .34, 380, 560));
            var hint = Stack(Heading("目录示例", B("查看说明   ›", Help)),
                Box(Line(Stack(T("作品库   /   RJ01234567 - 作品名称", 16, White, true), T("audio / main / 01 - 正篇.wav", 14, Dim).Margin(20, 10),
                    T("audio / main / 01 - 正篇.zh-Hans.vtt", 14, Dim).Margin(20, 8)),
                    Stack(T("可选资料", 14, Pink, true), T("cover.jpg      background.webp      work.json", 14, Dim).Margin(0, 10)).Margin(0, 0, 22)), Card, 22),
                Para(issues.Count > 0 ? string.Join("\n", issues.Take(4)) : "启动时自动扫描，也可在作品库手动刷新。").Margin(0, 18));
            return Stack(hero, hint.Margin(48, 0, 48, 34));
        }
        var highlights = all.OrderByDescending(x => x.Back != "").ThenByDescending(x => data.For(x).Stars).Take(5).ToList();
        featured = (featured + highlights.Count) % highlights.Count;
        var w = highlights[featured];
        var overlay = Stack(T("ı❙ı    焦点作品    ───    " + w.Id, 13, "#F8C2A3", true), HeroTitle(w),
            Credits(w), Chips(w), Row(Primary(data.For(w).State == 1 ? "▶   继续播放" : "▶   开始播放", () => Watch(w)), Love(w).Margin(10), Glyph("\uE712", () => Details(w), "作品详情")).Margin(0, 20))
            .Place(HorizontalAlignment.Stretch, VerticalAlignment.Center).Margin(52, 56, 200);
        var steps = Row(Glyph("\uE76B", () => { featured--; Draw(); }, "上一部"), T($"{featured + 1}   /   {highlights.Count}", 13, Dim), Glyph("\uE76C", () => { featured++; Draw(); }, "下一部")).Place(HorizontalAlignment.Right, VerticalAlignment.Bottom).Margin(0, 0, 40, 27);
        var pageBody = Stack().Margin(46, 0, 46, 32);
        void Section(string label, IEnumerable<Work> items, Action go, bool resume = false)
        {
            if (!items.Any())
                return;
            pageBody.Children.Add(Heading(label, B("查看全部   ›", go)));
            pageBody.Children.Add(Cards(items, resume, true));
        }
        Section("继续收听", all.Where(v => data.For(v).State == 1).OrderByDescending(v => data.For(v).Last), () => { ResetFilters(); browse.StateFilter = 2; Go("作品库"); }, true);
        Section("最近入库", all, () => { ResetFilters(); Go("作品库"); });
        var liked = all.Where(x => data.Fav(x) || data.For(x).Stars >= 4).ToList();
        if (liked.Count > 0)
        {
            var voices = liked.SelectMany(v => v.Cast).ToHashSet();
            var tags = liked.SelectMany(v => v.Tags).ToHashSet();
            Section("猜你喜欢", all.Where(x => data.For(x).State == 0).OrderByDescending(x => x.Tags.Count(tags.Contains) + x.Cast.Count(voices.Contains) * 3), () => { ResetFilters(); browse.StateFilter = 1; Go("作品库"); });
        }
        var totals = data.Log.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.Sum(l => l.Time));
        var actors = all.SelectMany(w => w.Cast.Select(name => (name, seconds: totals.GetValueOrDefault(w.Id)))).GroupBy(pair => pair.name)
            .OrderByDescending(g => g.Sum(item => item.seconds)).Take(8).Select(g => g.Key).ToArray();
        if (actors.Any())
        {
            pageBody.Children.Add(Heading("常听声优", B("查看全部   ›", () => { category = 0; Go("分类"); })));
            pageBody.Children.Add(Flow(actors.Select(s => Choice(s, () => Browse("声优", s))).ToArray()));
        }
        Section("重温收藏", all.Where(data.Fav).OrderBy(x => data.For(x).Last), () => Go("收藏夹"));
        if (random.Length == 0 || random.Any(v => !all.Contains(v)))
            random = all.OrderBy(_ => Random.Shared.Next()).Take(cols).ToArray();
        pageBody.Children.Add(Heading("随机探索", B("换一批", () => { random = []; Draw(); })));
        pageBody.Children.Add(Cards(random, false, true));
        return Stack(Hero(w, Layers(overlay, steps), Math.Clamp(ActualWidth * .345, 416, 610)), pageBody);
    }
    void Help() => Sheet("示例库结构", Para("在一个空文件夹下建立 LOCAL-0001 - 测试作品，再建立 audio 和 main 两层子文件夹。将一段本地音频按「01 - 标题.wav」的形式命名后放入 main，选择最外层的库目录即可。\n\n详细说明见便携版内的「音声库目录规范.md」。"));
    Button HeroTitle(Work w)
    {
        var title = T(w.Title, Math.Clamp(ActualWidth * .042, 36, 66), White, true);
        title.FontFamily = new FontFamily("SimSun");
        var btn = B(title, () => Details(w), "Transparent", w.Title);
        btn.HorizontalContentAlignment = HorizontalAlignment.Left;
        btn.Padding = new Thickness(0, 12, 0, 8);
        return btn;
    }
    UIElement Credits(Work w) => Flow(B("CV  " + w.Voice, () => { if (w.Cast.Length > 0) Browse("声优", w.Cast[0]); }),
        B(w.Circle, () => Browse("社团", w.Circle)), B(w.Series, () => Browse("系列", w.Series)), T(Clock(w.Duration), 14, Dim));
    UIElement Chips(Work w) => Flow(w.Tags.Take(8).Select(t => Choice(t, () => Browse("作品标签", t))).ToArray()).Margin(0, 9);
}
