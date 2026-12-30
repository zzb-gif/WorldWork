using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using WorldWork;
using WorldWork.Contracts;

if (!Directory.Exists("data/cn") || !File.Exists("WorldWork.slnx"))
    throw new InvalidOperationException("请从 WorldWork 仓库根目录运行。");
if (args.Length > 1 || (args.Length == 1 && args[0] is not ("check" or "build" or "serve")))
    throw new ArgumentException("使用 check、build 或 serve");
var catalog = new Catalog("data/cn");
Console.WriteLine($"Validated {catalog.All.Count} works / {catalog.All.Select(w => w.Field).Distinct().Count()} fields");
if (args.Contains("check")) return;

var output = Path.GetFullPath("dist");
Directory.CreateDirectory(output);
var assets = new[] { "site.css", "catalog.js", "atlas.svg" };
// Embed only the versioned UI symbols so the offline HTML also works over file://.
var icons = File.ReadAllText("src/WorldWork/assets/icons.svg")
    .Replace("<svg ", "<svg style=\"display:none\" aria-hidden=\"true\" ");
foreach (var asset in assets) File.Copy(Path.Combine("src/WorldWork/assets", asset), Path.Combine(output, asset), true);
await using (var services = new ServiceCollection().AddLogging().BuildServiceProvider())
await using (var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>()))
{
    async Task Render(string file, Work? work)
    {
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string,object?>
                { ["Catalog"] = catalog, ["Current"] = work });
            return (await renderer.RenderComponentAsync<Site>(parameters)).ToHtmlString();
        });
        html = html.Replace("<body>", "<body>" + icons).Replace("href=\"icons.svg#", "href=\"#");
        await File.WriteAllTextAsync(Path.Combine(output, file), "<!doctype html>\n" + html);
    }
    await Render("index.html", null);
    foreach (var work in catalog.All) await Render($"work-{work.Id}.html", work);
}
// Remove only obsolete generated detail pages, never an arbitrary directory.
foreach (var path in Directory.GetFiles(output, "work-*.html"))
    if (catalog.Find(Path.GetFileNameWithoutExtension(path)[5..]) is null) File.Delete(path);
Console.WriteLine("Built dist/index.html");
if (!args.Contains("serve")) return;
var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:5080");
var app = builder.Build();
using var files = new PhysicalFileProvider(output);
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
await app.RunAsync();
