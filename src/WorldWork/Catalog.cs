using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using WorldWork.Contracts;

namespace WorldWork;

public sealed class Catalog : IWorkCatalog
{
    private readonly Dictionary<string, Source> sources = new();
    private readonly Dictionary<string, Work> works = new();
    public IReadOnlyList<Work> All { get; }
    public Work? Find(string id) => works.GetValueOrDefault(id);
    public Source GetSource(string id) => sources[id];
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private static T Read<T>(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
                ?? throw new JsonException("空文档");
        }
        catch (JsonException e) { throw new InvalidDataException($"{path}: {e.Message}", e); }
    }

    public Catalog(string data)
    {
        foreach (var source in Read<Source[]>(Path.Combine(data, "sources.json")))
        {
            if (source is null || !ValidId(source.Id) || !sources.TryAdd(source.Id, source)
                || !Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https"
                || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment)
                || string.IsNullOrWhiteSpace(source.Title) || string.IsNullOrWhiteSpace(source.Region)
                || source.Checked == default)
                throw new InvalidDataException($"sources.json: 无效来源 {source?.Id}");
        }
        var codes = new HashSet<string>();
        foreach (var path in Directory.GetFiles(Path.Combine(data, "work"), "*.json").Order(StringComparer.Ordinal))
        {
            var w = Read<Work>(path);
            if (!ValidId(w.Id) || w.Id != Path.GetFileNameWithoutExtension(path) || !works.TryAdd(w.Id, w))
                throw new InvalidDataException($"{path}: ID 无效、重复或与文件名不一致");
            foreach (var p in typeof(Work).GetProperties())
                if (p.GetValue(w) is string value && string.IsNullOrWhiteSpace(value))
                    throw new InvalidDataException($"{path}: {p.Name} 不能为空");
            if (!sources.ContainsKey(w.SourceId) || w.Page < 1 || !Regex.IsMatch(w.Code, @"^\d-\d{2}-\d{2}-\d{2}$")
                || !codes.Add(w.SourceId + ":" + w.Code))
                throw new InvalidDataException($"{path}: 来源、页码或分类代码错误或重复");
            if (w.Tasks.Length < 3 || w.Keywords.Length == 0 || w.Tasks.Concat(w.Keywords).Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException($"{path}: 至少三项任务和一个检索词，不能有空值");
            if (Regex.IsMatch(w.Income + w.Capital, @"[\d￥¥$]"))
                throw new InvalidDataException($"{path}: 首版仅收录定性收支说明，金额需要独立证据和统计口径");
        }
        if (works.Count == 0) throw new InvalidDataException("目录为空");
        All = works.Values.ToArray();
    }

    private static bool ValidId(string id) => Regex.IsMatch(id, @"\A[a-z][a-z0-9-]{1,55}\z");
}
