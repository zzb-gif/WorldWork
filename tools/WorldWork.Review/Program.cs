using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Text.Encodings.Web;

try
{
    if (args is ["self-test"]) { ReviewTests.Run(); return 0; }
    if (args is not (["check", _] or ["draft", _]))
        throw new ArgumentException("Usage: check <base> | draft <base> | self-test");
    var baseId = Git("rev-parse", "--verify", "--end-of-options", args[1] + "^{commit}").Trim();
    var paths = Git("diff", "--no-renames", "--name-only", "-z", baseId, "--", "data/cn", "reviews/changes")
        .Split('\0', StringSplitOptions.RemoveEmptyEntries)
        .Concat(Git("ls-files", "--others", "--exclude-standard", "-z", "--", "data/cn", "reviews/changes")
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)).Distinct().Order(StringComparer.Ordinal);
    var changes = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
    var records = new List<Record>();
    foreach (var path in paths)
    {
        var exists = File.Exists(path);
        if (exists && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException($"不允许符号链接 {path}");
        var prior = Git("ls-tree", "--name-only", baseId, "--", path).Length != 0;
        if (path.StartsWith("reviews/changes/", StringComparison.Ordinal))
        {
            if (prior || !exists || !Regex.IsMatch(path, @"\Areviews/changes/[a-z0-9][a-z0-9-]*\.json\z"))
                throw new InvalidDataException($"记录只能追加。请使用新文件名 {path}");
            if (args[0] == "check") records.Add(Review.Parse(File.ReadAllText(path)));
            continue;
        }
        if (path != "data/cn/sources.json" && !Regex.IsMatch(path, @"\Adata/cn/work/[a-z][a-z0-9-]+\.json\z"))
            throw new InvalidDataException($"未识别的资料路径 {path}");
        var before = prior ? JsonNode.Parse(Git("show", baseId + ":" + path)) : null;
        var after = exists ? JsonNode.Parse(File.ReadAllText(path)) : null;
        if (prior && before is null || exists && after is null)
            throw new InvalidDataException($"资料不能为 null {path}");
        Review.Diff(path + "#", before, after, changes);
    }
    if (args[0] == "draft")
    {
        var items = changes.Select(e => new Claim(e.Key, e.Value, "", "", "", "", "")).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new Record("", items), Review.Format));
        return 0;
    }
    Review.Validate(changes, records);
    Console.WriteLine($"PASS evidence: {changes.Count} changed values, {records.Count} records. Human review still required.");
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine("Evidence check failed: " + e.Message);
    return 1;
}

static string Git(params string[] args)
{
    var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
    foreach (var arg in args) start.ArgumentList.Add(arg);
    using var git = Process.Start(start)!;
    var output = git.StandardOutput.ReadToEnd();
    git.WaitForExit();
    if (git.ExitCode != 0) throw new InvalidOperationException("git " + args[0] + " failed");
    return output;
}

record Record(string Reason, Claim[] Items);
record Claim(string Path, JsonNode? Value, string Kind, string Url, string Locator, string Scope, string Checked);

static class Review
{
    internal static readonly JsonSerializerOptions Format = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static Record Parse(string text) => JsonSerializer.Deserialize<Record>(text, Format)
        ?? throw new InvalidDataException("记录为空");

    // Split arrays into claims so one citation cannot silently cover a changed task list.
    public static void Diff(string path, JsonNode? before, JsonNode? after, IDictionary<string, JsonNode?> result)
    {
        if (JsonNode.DeepEquals(before, after)) return;
        if (after is JsonObject || (after == null && before is JsonObject))
        {
            var left = before as JsonObject ?? new();
            var right = after as JsonObject ?? new();
            foreach (var key in left.Select(x => x.Key).Union(right.Select(x => x.Key)))
                Diff(path + "/" + key.Replace("~","~0").Replace("/","~1"), left[key], right[key], result);
        }
        else if (after is JsonArray || (after == null && before is JsonArray))
        {
            var left = before as JsonArray ?? new();
            var right = after as JsonArray ?? new();
            for (int i=0; i<Math.Max(left.Count, right.Count); i++)
                Diff(path + "/" + i, i < left.Count ? left[i] : null, i < right.Count ? right[i] : null, result);
        }
        else result.Add(path, after);
    }

    public static void Validate(IDictionary<string, JsonNode?> changes, IEnumerable<Record> records)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            if (string.IsNullOrWhiteSpace(record.Reason) || record.Items.Length == 0)
                throw new InvalidDataException("请说明修订原因并提供变更明细");
            foreach (var item in record.Items)
            {
                if (item == null || !seen.Add(item.Path) || !changes.TryGetValue(item.Path, out var actual)
                    || !JsonNode.DeepEquals(item.Value, actual))
                    throw new InvalidDataException($"重复、过期或无对应变更的记录 {item?.Path}");
                if (item.Kind is not ("fact" or "example" or "advice" or "correction")
                    || !Uri.TryCreate(item.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
                    || uri.UserInfo.Length != 0 || string.IsNullOrWhiteSpace(item.Locator)
                    || string.IsNullOrWhiteSpace(item.Scope)
                    || !DateOnly.TryParseExact(item.Checked, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out var day)
                    || day > DateOnly.FromDateTime(DateTime.UtcNow.AddHours(8)))
                    throw new InvalidDataException($"缺少类型、HTTPS 来源、定位、适用范围或有效核对日期 {item.Path}");
            }
        }
        var missing = changes.Keys.Except(seen).ToArray();
        if (missing.Length > 0)
            throw new InvalidDataException("请逐项补充依据，参见 reviews/README.md。缺失 " + string.Join(", ",missing));
    }
}
