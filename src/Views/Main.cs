using System.ComponentModel;
using System.Windows.Shell;
using static Asmr.UI;
using static Asmr.Util;
using static System.Windows.HorizontalAlignment;
using static System.Windows.VerticalAlignment;

namespace Asmr;

public partial class Main : Window
{
    readonly Store store = new(App.Base);
    readonly Engine engine = new(App.Test);
    readonly Taxonomy taxonomy;
    readonly Grid root = new(), content = new(), overlay = new();
    readonly TextBox search = new() { Width = 200, ToolTip = "搜索作品、声优、社团、编号、标签  Ctrl+F" };
    readonly TextBlock status = T("", 12, Dim), toast = T("", 14);
    readonly DispatcherTimer dismiss = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly CancellationTokenSource shutdown = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    Profile data;
    List<Work> library;
    List<Work> works => library.Where(w => !w.Missing).ToList();
    Work? detail;
    string page = "首页", version = "", folder = "我的收藏";
    readonly Stack<(string name, Work? work, string group, double scroll, string query)> previous = new();
    ScrollViewer? viewer;
    int featured, tab, category;
    bool scanning, closing, suppressSearch, restoreFull;
    WindowState beforeFull;
    List<string> issues = [];
    readonly string dictionaryWarning = "";
    TextBlock? searchHint;
    string[] states = ["未听", "收听中", "已听完"];
    readonly string[] pages = ["首页", "作品库", "分类", "收藏夹", "历史", "统计", "设置"];
    public Main()
    {
        Title = "asmr_player";
        Width = Math.Min(1390, SystemParameters.WorkArea.Width * .91);
        Height = Math.Min(900, SystemParameters.WorkArea.Height * .91);
        MinWidth = 950;
        MinHeight = 635;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Paint(Paper);
        Foreground = Paint(White);
        FontFamily = new FontFamily("Microsoft YaHei UI");
        FontSize = 14;
        UseLayoutRounding = true;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 31, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
        data = store.Read<Profile>("profile");
        Pink = data.Accent;
        library = store.Read<List<Work>>("works");
        try
        {
            var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tags.json"));
            taxonomy = new(source);
            store.Save("last-dictionary", new[] { source });
        }
        catch (Exception ex)
        {
            var previous = store.Read<List<string>>("last-dictionary").FirstOrDefault();
            taxonomy = previous == null ? new Taxonomy() : new Taxonomy(previous);
            dictionaryWarning = (previous == null ? "词典不可用 · " : "已沿用上次有效词典 · ") + ex.Message;
            issues.Add(dictionaryWarning);
        }
        ApplyEdits();
        root.Background = Paint(Paper);
        active = works.FirstOrDefault(w => w.Id == data.Current);
        Content = root;
        var bar = Box(toast, "#FB47303B", 13).Place(HorizontalAlignment.Center, VerticalAlignment.Bottom).Margin(0, 0, 0, 104);
        toast.TextWrapping = TextWrapping.Wrap;
        toast.MaxWidth = 650;
        bar.Visibility = Visibility.Collapsed;
        bar.IsHitTestVisible = false;
        toast.Tag = bar;
        root.Children.Add(content);
        root.Children.Add(overlay);
        root.Children.Add(bar);
        dismiss.Tick += (_, _) => { bar.Visibility = Visibility.Collapsed; dismiss.Stop(); };
        search.TextChanged += (_, _) =>
        {
            if (searchHint != null)
                searchHint.Visibility = search.Text == "" ? Visibility.Visible : Visibility.Hidden;
            if (suppressSearch)
                return;
            if (page != "作品库" || viewer == null)
                Go("作品库");
            else
            {
                browse.ResultCount = 30;
                viewer.Content = LibraryPage();
                viewer.ScrollToTop();
            }
        };
        PreviewKeyDown += Keys;
        PreviewMouseDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.XButton1)
                return;
            e.Handled = true;
            if (recording != "")
            {
                recording = "";
                Draw();
                return;
            }
            Back();
        };
        Loaded += (_, _) => { Draw(false); if (!App.Test && data.Roots.Count > 0) _ = Scan(); };
        timer.Tick += Tick;
        timer.Start();
        engine.Frame += s => { frame = s; if (videoView != null) videoView.Source = s; if (miniVideo != null) miniVideo.Source = s; };
        ApplyVolume();
        engine.Ready += Ready;
        engine.Ended += End;
        engine.Failed += TryFallback;
        Closing += ExitApp;
    }
    void ExitApp(object? sender, CancelEventArgs e)
    {
        closing = true;
        shutdown.Cancel();
        timer.Stop();
        HideMini();
        Unregister();
        Keep();
        Save();
        engine.Dispose();
    }
    void Save()
    {
        store.Save("profile", data);
    }
    void Notify(string s)
    {
        toast.Text = s;
        ((Border)toast.Tag).Visibility = Visibility.Visible;
        dismiss.Stop();
        dismiss.Start();
    }
    void AddRoot()
    {
        if (scanning)
        {
            Notify("请等待本次扫描完成");
            return;
        }
        var pick = new Microsoft.Win32.OpenFolderDialog { Title = "选择包含标准作品目录的本地文件夹" };
        if (pick.ShowDialog(this) != true)
            return;
        if (!Catalog.Local(pick.FolderName))
        {
            Notify("请选择本机目录");
            return;
        }
        if (!data.Roots.Contains(pick.FolderName, StringComparer.OrdinalIgnoreCase))
            data.Roots.Add(pick.FolderName);
        Save();
        _ = Scan();
    }
    async Task Scan(bool rebuild = false)
    {
        if (scanning)
        {
            Notify("正在扫描");
            return;
        }
        scanning = true;
        status.Text = "正在扫描…";
        var roots = data.Roots.ToArray();
        try
        {
            var catalog = new Catalog(store, taxonomy);
            var old = library.Select(w => sourceInfo.GetValueOrDefault(w.Id, w).Copy()).ToList();
            var list = await Task.Run(() =>
            {
                if (rebuild)
                {
                    using var db = store.Open();
                    using var c = db.CreateCommand();
                    c.CommandText = "DELETE FROM durations";
                    c.ExecuteNonQuery();
                }
                return catalog.Scan(roots, old, null, shutdown.Token);
            });
            if (closing)
                return;
            library = list;
            issues = catalog.Issues;
            if (dictionaryWarning != "")
                issues.Insert(0, dictionaryWarning);
            store.Save("works", list);
            ApplyEdits();
            if (detail != null)
                detail = list.FirstOrDefault(w => w.Id == detail.Id) ?? detail;
            if (!loaded)
            {
                active = works.FirstOrDefault(w => w.Id == data.Current);
                currentGroup = null;
                currentTrack = null;
                if (active == null && stage)
                    LeaveStage();
            }
            Invalidate();
            featured = 0;
            Notify($"已收录 {works.Count} 部作品" + (issues.Count > 0 ? $" · {issues.Count} 条扫描提示" : ""));
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { Notify("扫描未完成 · " + e.Message); }
        finally { scanning = false; status.Text = ""; if (!closing) Draw(); }
    }
    void Go(string dest, Work? work = null)
    {
        recording = "";
        if (stage)
            LeaveStage();
        if (dest != page || dest == "详情")
            previous.Push((page, detail, version, viewer?.VerticalOffset ?? 0, search.Text));
        page = dest;
        detail = work;
        version = work == null ? "" : data.For(work).Group;
        if (page != "作品库")
        {
            suppressSearch = true;
            search.Clear();
            suppressSearch = false;
        }
        Draw(false);
    }
    void Back()
    {
        if (overlay.Children.Count > 0)
        {
            cueButtons.Clear();
            overlay.Children.Clear();
            sideName = "";
            return;
        }
        if (stage)
        {
            LeaveStage();
            return;
        }
        if (previous.TryPop(out var item))
        {
            suppressSearch = true;
            search.Text = item.query;
            suppressSearch = false;
            (page, detail, version) = (item.name, item.work == null ? null : works.FirstOrDefault(w => w.Id == item.work.Id), item.group);
            if (page == "详情" && detail == null)
                page = "作品库";
            Draw(false);
            viewer?.ScrollToVerticalOffset(item.scroll);
        }
        else if (page != "首页")
            Go("首页");
    }
    void Draw(bool preserve = true)
    {
        if (closing)
            return;
        bool editing = search.IsKeyboardFocusWithin;
        int caret = search.CaretIndex;
        double scroll = preserve ? viewer?.VerticalOffset ?? 0 : 0;
        content.Children.Clear();
        videoView = null;
        movieLines.Clear();
        cinema = null;
        topControls = bottomControls = null;
        sliders.Clear();
        times.Clear();
        playIcons.Clear();
        if (stage && active != null)
        {
            viewer = null;
            StagePage();
            return;
        }
        var baseGrid = new Grid();
        baseGrid.RowDefinitions.Add(new RowDefinition());
        baseGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.Children.Add(baseGrid);
        var area = page switch
        {
            "首页" => Home(),
            "作品库" => LibraryPage(),
            "详情" when detail != null => DetailPage(detail),
            "分类" => Categories(),
            "收藏夹" => Favorites(),
            "历史" => HistoryPage(),
            "统计" => Stats(),
            "设置" => SettingsPage(),
            _ => Home()
        };
        viewer = Scroll(area);
        baseGrid.Children.Add(viewer);
        var chrome = Header();
        baseGrid.Children.Add(chrome);
        viewer.ScrollChanged += (_, _) => chrome.Background = viewer.VerticalOffset > 10 || page is not ("首页" or "详情") ? Paint("#FC110F13") : Fade("#BE0E080E", "#000E080E", true);
        if (active != null)
        {
            var dock = Dock();
            Grid.SetRow(dock, 1);
            baseGrid.Children.Add(dock);
        }
        viewer.ScrollToVerticalOffset(scroll);
        if (editing)
            Dispatcher.BeginInvoke(() => { search.Focus(); search.CaretIndex = Math.Min(caret, search.Text.Length); });
    }
    Border Header()
    {
        if (search.Parent is Panel old)
            old.Children.Remove(search);
        var nav = Row();
        foreach (var name in pages[..^1])
        {
            var b = B(T(name, 14, page == name ? White : Dim, page == name), () => Go(name));
            var line = new Border { BorderBrush = Paint(page == name ? Pink : "Transparent"), BorderThickness = new Thickness(0, 0, 0, 2), Child = b };
            nav.Children.Add(line.Margin(0, 0, 5));
        }
        var brand = Row(T("ı❙ı", 25, Pink, true), T("  asmr_player", 18, White, true));

        search.Width = ActualWidth < 1110 ? 146 : 206;
        var tip = searchHint = T("搜索作品、声优、标签", 12, Dim);
        tip.IsHitTestVisible = false;
        var field = Layers(tip.Margin(11), search);
        search.Background = Paint("#151E191F");
        tip.Visibility = search.Text == "" ? Visibility.Visible : Visibility.Hidden;
        var tools = Row(Glyph("\uE721", SearchFocus, "搜索"), field, Glyph("\uE713", () => Go("设置"), "设置", page == "设置"));
        var ctrls = Row(Glyph("\uE921", () => WindowState = WindowState.Minimized, "最小化", false, 12), Glyph("\uE922", Maximize, "最大化", false, 12), Glyph("\uE8BB", Close, "关闭", false, 12));
        WindowChrome.SetIsHitTestVisibleInChrome(ctrls, true);
        var top = Line(brand.Margin(35), ctrls.Margin(0, 0, 8), null);
        top.Height = 33;
        if (status.Parent is Panel parent)
            parent.Children.Remove(status);
        var lower = Line(nav.Margin(29), tools.Margin(0, 0, 20), status);
        var bar = Box(Stack(top, lower), "Transparent", 0, 0).Place(HorizontalAlignment.Stretch, VerticalAlignment.Top);
        bar.Background = page is "首页" or "详情" ? Fade("#CE0E080E", "#000E080E", true) : Paint(Paper);
        return bar;
    }
    void Maximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void SearchFocus()
    {
        if (page != "作品库")
            Go("作品库");
        search.Focus();
        search.SelectAll();
    }
    void Sheet(string title, FrameworkElement body, string key = "dialog")
    {
        overlay.Children.Clear();
        sideName = key;
        var dismissArea = new Border { Background = Paint("#69060009") };
        dismissArea.MouseLeftButtonDown += (_, _) => Back();
        overlay.Children.Add(dismissArea);
        var area = new DockPanel();
        var head = Heading(title, Glyph("\uE8BB", Back, "关闭"));
        DockPanel.SetDock(head, System.Windows.Controls.Dock.Top);
        area.Children.Add(head);
        area.Children.Add(Scroll(body));
        var panel = Box(area, "#F3201921", 22, 0).Place(HorizontalAlignment.Right, VerticalAlignment.Stretch);
        panel.Width = 440;
        overlay.Children.Add(panel);
        WindowChrome.SetIsHitTestVisibleInChrome(panel, true);
    }
    void Change(Action a)
    {
        a();
        Save();
        Draw();
    }
    StackPanel Body(params UIElement[] controls) => Stack(controls).Margin(46, 103, 46, 40);
}
