using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Modron.Web;
using Modron.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Content is data. Achievements, loot, templates and the starting board come from
// the canonical YAML files, embedded at build.
builder.Services.AddSingleton(new PartyState(
    ContentYaml.ParseAchievements(ReadEmbedded("content.achievements.yaml")),
    ContentYaml.ParseLoot(ReadEmbedded("content.loot.yaml")),
    ContentYaml.ParseTemplates(ReadEmbedded("content.quest-templates.yaml")),
    ContentYaml.ParseSeedQuests(ReadEmbedded("content.seed-quests.yaml"))));

await builder.Build().RunAsync();

static string ReadEmbedded(string name)
{
    using var stream = typeof(App).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"Embedded content '{name}' is missing.");
    using var reader = new StreamReader(stream);

    return reader.ReadToEnd();
}
