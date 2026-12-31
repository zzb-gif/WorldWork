using System.Text.Json.Nodes;

static class ReviewTests
{
    public static void Run()
    {
        var diff = new Dictionary<string,JsonNode?>();
        var before = JsonNode.Parse("""{"tasks":["A","B"],"name":"same"}""");
        var after = JsonNode.Parse("""{"tasks":["A","C"],"name":"same"}""");
        Review.Diff("work#",before,after,diff);
        var item = new Claim("work#/tasks/1","C","fact","https://example.org/doc","p.2","test","2025-01-01");
        Record Entry(params Claim[] items) => new("test",items);
        void Reject(params Record[] entries)
        {
            try { Review.Validate(diff,entries); }
            catch (InvalidDataException) { return; }
            throw new Exception("Expected evidence rejection");
        }
        Review.Validate(diff,[Entry(item)]);
        Reject();
        Reject(Entry(item with { Value="B" }));
        Reject(Entry(item with { Locator=" " }));
        Reject(Entry(item with { Url="file:///private" }));
        Reject(Entry(item with { Checked="2099-01-01" }));
        Reject(Entry(item,item));
        Reject(Entry(item with { Path="work#/tasks/0" }));
        diff.Clear();
        Review.Diff("sources#",null,JsonNode.Parse("""[{"url":"new","title":"title"}]"""),diff);
        if (diff.Count != 2 || !diff.ContainsKey("sources#/0/url")) throw new Exception("source addition missed");
        Reject();
        diff.Clear();
        Review.Diff("work#",before,null,diff);
        if (diff.Count != 3 || diff.Values.Any(x => x != null)) throw new Exception("deletion missed");
        Reject();
        Console.WriteLine("PASS review cases: field changes, stale evidence, blanks, URL, date, duplicates, source and deletion");
    }
}
