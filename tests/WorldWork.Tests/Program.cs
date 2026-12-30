using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WorldWork;

static void Expect(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
}

var catalog = new Catalog("data/cn");
Expect(catalog.All.GroupBy(w => w.Field).Count(g => g.Count() >= 3) >= 5, "至少五个领域各三项");
Expect(new[] {"受雇","独立接单","自主经营"}.All(m => catalog.All.Any(w => w.Mode == m)), "工作方式示例不全");
Expect(catalog.Find("no-such-work") == null, "未知 ID");
var home = WebUtility.HtmlDecode(File.ReadAllText("dist/index.html"));
Expect(Regex.Matches(home, "class=\"card\"").Count == catalog.All.Count, "目录数量");
Expect(Directory.GetFiles("dist", "work-*.html").Length == catalog.All.Count, "残留或缺少详情页");
foreach (var w in catalog.All)
{
    var file = $"work-{w.Id}.html";
    Expect(home.Contains(file) && home.Contains(w.Name), file);
    var html = WebUtility.HtmlDecode(File.ReadAllText("dist/" + file));
    foreach (var item in w.Tasks.Append(w.Name).Append(w.Check).Append(w.Capital).Append(w.Exercise)
        .Append(w.Code).Append(catalog.GetSource(w.SourceId).Url + "#page=" + w.Page).Append("CC BY-NC 4.0"))
        Expect(html.Contains(item), $"{file} 缺少 {item}");
}
foreach (var path in Directory.GetFiles("dist", "*.html"))
{
    var html = File.ReadAllText(path);
    Expect(!html.Contains(".local/") && !html.Contains("file:///"), "私人路径");
    foreach (Match match in Regex.Matches(html, "(?:href|src)=\"([^\"#?]+)"))
    {
        var url = match.Groups[1].Value;
        if (!url.StartsWith("https://"))
            Expect(!Path.IsPathRooted(url) && File.Exists(Path.Combine("dist",url)), $"{path}: {url}");
    }
}
Console.WriteLine($"PASS {catalog.All.Count} profiles, coverage, license, evidence and local links");

using var temp = new TempData();
File.Copy("data/cn/sources.json", Path.Combine(temp.Root, "sources.json"));
var sample = Directory.GetFiles("data/cn/work","*.json").First();
File.Copy(sample, Path.Combine(temp.Root,"work",Path.GetFileName(sample)));
var entry = JsonNode.Parse(File.ReadAllText(sample))!.AsObject();
entry["id"] = "new-work";
var extra = Path.Combine(temp.Root, "work", "new-work.json");
void Reject(string key, JsonNode? value)
{
    var copy = entry.DeepClone();
    copy[key] = value;
    File.WriteAllText(extra, copy.ToJsonString());
    try { _ = new Catalog(temp.Root); }
    catch (InvalidDataException) { return; }
    throw new Exception($"应拒绝 {key}");
}
Reject("code",entry["code"]!.DeepClone());
entry["code"] = "9-99-99-99";
Reject("id","../outside");
Reject("sourceId","missing");
Reject("name"," ");
Reject("income","￥100");
Reject("tasks",new JsonArray("仅一项"));
Reject("privateNote","未批准字段");
Reject("risk",null);
File.WriteAllText(extra, entry.ToJsonString());
Expect(new Catalog(temp.Root).Find("new-work") != null,"新增仅需资料");
Console.WriteLine("PASS isolated contribution and 8 invalid data cases");

sealed class TempData : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("worldwork-").FullName;
    public TempData() => Directory.CreateDirectory(Path.Combine(Root, "work"));
    public void Dispose() => Directory.Delete(Root, true);
}
