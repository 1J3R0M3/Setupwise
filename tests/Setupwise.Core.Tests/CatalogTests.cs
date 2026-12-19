using System.Globalization;
using System.Text.Json;
using Setupwise.Core.Catalog;
using Setupwise.Core.Distribution;

namespace Setupwise.Core.Tests;

public class CatalogTests
{
    [Fact]
    public void Shipped_catalog_is_valid()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "catalog.json"));
        var catalog = CatalogLoader.Load(stream);

        Assert.Empty(CatalogLoader.Validate(catalog));
        Assert.NotEmpty(catalog.Categories);
        Assert.NotEmpty(catalog.Profiles);
        Assert.All(catalog.Categories, c => Assert.NotEmpty(catalog.AppsIn(c.Id)));
    }

    [Fact]
    public void Shipped_catalog_is_translated_to_german()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "catalog.json"));
        var catalog = CatalogLoader.Load(stream);

        var missing = catalog.Categories.Where(c => !c.Name.Values.ContainsKey("de")).Select(c => c.Id)
            .Concat(catalog.Profiles.Where(p => !p.Name.Values.ContainsKey("de")).Select(p => p.Id))
            .Concat(catalog.Apps.Where(a => a.Description is not null && !a.Description.Values.ContainsKey("de")).Select(a => a.Id));
        Assert.Empty(missing);
    }

    [Fact]
    public void App_names_can_be_translated()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "catalog.json"));
        var firefox = CatalogLoader.Load(stream).Apps.Single(a => a.Id == "Mozilla.Firefox.de");

        Assert.Equal("Mozilla Firefox (Deutsch)", firefox.Name.Get(CultureInfo.GetCultureInfo("de-DE")));
        Assert.Equal("Mozilla Firefox (German)", firefox.Name.Get(CultureInfo.GetCultureInfo("en-US")));
    }

    [Fact]
    public void Shipped_catalog_marks_paid_apps()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "catalog.json"));
        var apps = CatalogLoader.Load(stream).Apps.ToDictionary(a => a.Id);

        Assert.Equal(AppCost.Trial, apps["Tonec.InternetDownloadManager"].Cost);
        Assert.Equal(AppCost.Paid, apps["MullvadVPN.MullvadVPN"].Cost);
        Assert.Equal(AppCost.Free, apps["7zip.7zip"].Cost);
    }

    [Theory]
    [InlineData("", AppCost.Free)]
    [InlineData(", \"cost\": \"trial\"", AppCost.Trial)]
    [InlineData(", \"cost\": \"paid\"", AppCost.Paid)]
    public void App_cost_is_read_from_the_catalog(string costField, AppCost expected)
    {
        Assert.Equal(expected, LoadWithCost(costField).Apps.Single().Cost);
    }

    [Theory]
    [InlineData("\"expensive\"")]
    [InlineData("\"1\"")]
    [InlineData("1")]
    public void Unknown_app_cost_is_rejected(string value)
    {
        Assert.Throws<JsonException>(() => LoadWithCost($", \"cost\": {value}"));
    }

    [Fact]
    public void Validation_reports_combined_app_costs()
    {
        Assert.Contains(CatalogLoader.Validate(LoadWithCost(", \"cost\": \"trial, paid\"")), e => e.Contains("invalid cost", StringComparison.Ordinal));
    }

    private static AppCatalog LoadWithCost(string costField) => CatalogLoader.Load($$"""
        {
          "categories": [ { "id": "tools", "name": "Tools" } ],
          "apps": [ { "id": "Vendor.App", "name": "App", "category": "tools"{{costField}} } ]
        }
        """);

    [Fact]
    public void Validation_reports_broken_references()
    {
        var catalog = CatalogLoader.Load("""
            {
              "categories": [ { "id": "tools", "name": "Tools" } ],
              "apps": [
                { "id": "Vendor.App", "name": "App", "category": "tools" },
                { "id": "vendor.app", "name": "Duplicate", "category": "tools" },
                { "id": "Bad Id", "name": "Bad", "category": "missing" },
              ],
              "profiles": [ { "id": "p", "name": "P", "apps": [ "Vendor.App", "Nope.Nope" ] } ]
            }
            """);

        var errors = CatalogLoader.Validate(catalog);

        Assert.Contains(errors, e => e.Contains("Duplicate app id", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("invalid winget id", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("unknown category 'missing'", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("unknown app 'Nope.Nope'", StringComparison.Ordinal));
    }

    [Fact]
    public void Store_build_leaves_out_hidden_apps_and_what_becomes_empty()
    {
        var catalog = CatalogLoader.Load("""
            {
              "categories": [ { "id": "tools", "name": "Tools" }, { "id": "tweaks", "name": "Tweaks" } ],
              "apps": [
                { "id": "Vendor.App", "name": "App", "category": "tools" },
                { "id": "Vendor.Tweak", "name": "Tweak", "category": "tweaks", "hideInStore": true },
              ],
              "profiles": [
                { "id": "mixed", "name": "Mixed", "apps": [ "Vendor.App", "Vendor.Tweak" ] },
                { "id": "only-hidden", "name": "Only hidden", "apps": [ "Vendor.Tweak" ] }
              ]
            }
            """);

        var store = catalog.For(BuildFlavor.Store);

        Assert.Equal(["Vendor.App"], store.Apps.Select(a => a.Id));
        Assert.Equal(["tools"], store.Categories.Select(c => c.Id));
        Assert.Equal(["Vendor.App"], Assert.Single(store.Profiles).Apps);
        Assert.Empty(CatalogLoader.Validate(store));
        Assert.Same(catalog, catalog.For(BuildFlavor.Standard));
    }

    [Fact]
    public void Shipped_catalog_is_valid_in_the_Store_build()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "catalog.json"));
        var catalog = CatalogLoader.Load(stream);
        var store = catalog.For(BuildFlavor.Store);

        Assert.Empty(CatalogLoader.Validate(store));
        Assert.Contains(catalog.Apps, a => a.HideInStore);
        Assert.Equal(catalog.Profiles.Select(p => p.Apps.Count), store.Profiles.Select(p => p.Apps.Count)); // profiles stay complete
    }

    [Theory]
    [InlineData("de-DE", "Werkzeuge")]
    [InlineData("de-AT", "Werkzeuge")]
    [InlineData("fr-FR", "Tools")]
    [InlineData("en-US", "Tools")]
    public void Localized_text_falls_back_sensibly(string culture, string expected)
    {
        var text = new LocalizedText(new Dictionary<string, string> { ["en"] = "Tools", ["de"] = "Werkzeuge" });
        Assert.Equal(expected, text.Get(CultureInfo.GetCultureInfo(culture)));
    }
}
