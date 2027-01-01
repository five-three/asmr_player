using static Asmr.Util;

namespace Asmr;

public class Taxonomy
{
    public Taxonomy()
    {
    }
    public Dictionary<string, string[]> Groups { get; } = new();
    public Dictionary<string, string> Alias { get; } = new();
    public Taxonomy(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var ids = new HashSet<string>();
        foreach (var group in doc.RootElement.GetProperty("groups").EnumerateArray())
        {
            List<string> set = [];
            foreach (var tag in group.GetProperty("tags").EnumerateArray())
            {
                if (!ids.Add(tag.GetProperty("id").GetString()!))
                    throw new InvalidDataException("重复标签编号");
                var name = tag.GetProperty("name").GetString()!;
                set.Add(name);
                foreach (var alias in tag.GetProperty("aliases").EnumerateArray().Select(j => j.GetString()!).Append(name))
                    if (!Alias.TryAdd(Norm(alias), name))
                        throw new InvalidDataException("标签别名冲突：" + alias);
            }
            Groups.Add(group.GetProperty("name").GetString()!, set.ToArray());
        }
    }
}
