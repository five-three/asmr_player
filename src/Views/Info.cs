using static Asmr.UI;

namespace Asmr;

public partial class Main
{
    readonly Dictionary<string, Work> sourceInfo = new();
    static Dictionary<string, string> Fields(Work w) => new()
    {
        ["标题"] = w.Title,
        ["原名"] = w.Original,
        ["社团"] = w.Circle,
        ["系列"] = w.Series,
        ["声优"] = string.Join("、", w.Cast),
        ["作品标签"] = string.Join("、", w.Tags),
        ["简介"] = w.Description
    };
    static string[] SplitNames(string value) => value.Split(['、', ',', '，', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
    void ApplyEdits()
    {
        sourceInfo.Clear();
        foreach (var w in library)
        {
            sourceInfo[w.Id] = w.Copy();
            ApplyOne(w);
        }
    }
    void ApplyOne(Work w)
    {
        var fields = Fields(sourceInfo[w.Id]);
        if (data.Marks.TryGetValue(w.Id, out var m))
            foreach (var (key, v) in m.Edits)
                fields[key] = v;
        w.Title = fields["标题"];
        w.Original = fields["原名"];
        w.Circle = fields["社团"];
        w.Series = fields["系列"];
        w.Description = fields["简介"];
        w.Cast = SplitNames(fields["声优"]);
        w.Tags = SplitNames(fields["作品标签"]);
    }
    void EditInfo(Work w)
    {
        var form = Stack(Para("修改保存在本机，重扫时只保留你改过的字段。多个声优或标签用顿号分隔，作品标签沿用标签词典。").Margin(0, 0, 0, 9));
        var boxes = new Dictionary<string, TextBox>();
        foreach (var (key, value) in Fields(w))
        {
            var box = boxes[key] = new TextBox { Text = value, AcceptsReturn = key == "简介", TextWrapping = TextWrapping.Wrap, MinHeight = key == "简介" ? 96 : 30 };
            form.Children.Add(T(key, 13, Dim).Margin(0, 10, 0, 5));
            form.Children.Add(box);
        }
        void Finish(Dictionary<string, string> edits)
        {
            var target = library.FirstOrDefault(item => item.Id == w.Id);
            if (target == null)
            {
                Back();
                Notify("该作品已移出库");
                return;
            }
            data.For(w).Edits = edits;
            ApplyOne(target);
            Back();
            Save();
            Draw();
        }
        form.Children.Add(Row(Primary("保存修改", () =>
        {
            if (boxes["标题"].Text.Trim() == "")
            {
                Notify("请填写作品标题");
                return;
            }
            List<string> tags = [];
            foreach (var label in SplitNames(boxes["作品标签"].Text))
            {
                if (!taxonomy.Alias.TryGetValue(Util.Norm(label), out var tag))
                {
                    Notify("词典中没有「" + label + "」，可添加为个人标签");
                    return;
                }
                tags.Add(tag);
            }
            boxes["作品标签"].Text = string.Join("、", tags.Distinct());
            if (!sourceInfo.TryGetValue(w.Id, out var original))
            {
                Notify("作品已移出库");
                return;
            }
            var source = Fields(original);
            Finish(boxes.Where(p => p.Value.Text.Trim() != source[p.Key]).ToDictionary(p => p.Key, p => p.Value.Text.Trim()));
        }), B("恢复源文件资料", () => Finish(new())).Margin(12)).Margin(0, 20));
        Sheet("编辑作品资料", form);
    }
}
