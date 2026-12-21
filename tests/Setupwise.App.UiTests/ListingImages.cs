using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.App.Models;
using Setupwise.App.Services;
using Setupwise.App.ViewModels;
using Setupwise.App.Views;
using Setupwise.Core.Catalog;
using Setupwise.Core.Distribution;
using Setupwise.Core.Icons;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Setupwise.App.UiTests;

/// <summary>
/// The images of the README (Standard build) and of the Microsoft Store listing (Store build). Started by
/// scripts/Update-Screenshots.ps1, skipped in a normal test run: it overwrites files in docs and downloads the app
/// icons from the vendors' sites, like the app does.
/// </summary>
public partial class ScreenshotTests
{
    private const string UpdateVariable = "SETUPWISE_UPDATE_SCREENSHOTS";
    private static readonly TimeSpan IconTimeout = TimeSpan.FromSeconds(60);

    private static bool UpdatesListingImages => Environment.GetEnvironmentVariable(UpdateVariable) == "1";

    [Fact]
    public void Update_the_listing_images()
    {
        Assert.SkipUnless(UpdatesListingImages, $"Runs only with {UpdateVariable}=1 (scripts/Update-Screenshots.ps1).");
        RunOnUiThread(RenderListingImages);
    }

    private static void RenderListingImages()
    {
        Environment.SetEnvironmentVariable("SETUPWISE_DATA_DIR", Directory.CreateTempSubdirectory("setupwise-ui-").FullName);
        var app = CreateApplication();
        using var http = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.All }) { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (Windows NT 10.0; Win64; x64) Setupwise/{AppPaths.AppVersionText}"); // like App

        var docs = Path.Combine(RepositoryRoot(), "docs");
        foreach (var language in new[] { "de", "en" })
        {
            if (AppPaths.Flavor == BuildFlavor.Store)
            {
                // The file names set the order in the Store.
                RenderListing(app, http, language, ApplicationTheme.Light, new Size(1440, 900), scale: 1.5, // 2160 × 1350
                    page => Path.Combine(docs, "store-screenshots", language, page + ".png"),
                    vm => [("1-start", vm.Home), ("2-selection", vm.Selection), ("3-category", FirstCategory(vm)),
                        ("4-updates", vm.Updates), ("5-search", vm.Search), ("6-installed", vm.Installed)]);
            }
            else
            {
                foreach (var theme in new[] { ApplicationTheme.Light, ApplicationTheme.Dark })
                {
                    RenderListing(app, http, language, theme, new Size(1280, 820), scale: 1,
                        page => Path.Combine(docs, "screenshots", $"{language}-{theme.ToString().ToLowerInvariant()}-{page}.png"),
                        vm => [("start", vm.Home), ("selection", vm.Selection), ("category", FirstCategory(vm)), ("tweaks", vm.Tweaks!)]);
                }
            }
        }
    }

    private static PageViewModel FirstCategory(MainViewModel vm) => vm.NavItems.First(n => n.Page is CategoryViewModel).Page;

    private static void RenderListing(Application app, HttpClient http, string language, ApplicationTheme theme, Size size, double scale,
        Func<string, string> path, Func<MainViewModel, IReadOnlyList<(string Name, PageViewModel Page)>> pages)
    {
        Loc.Instance.Load(language);
        ApplicationThemeManager.Apply(theme, WindowBackdropType.None, true);

        // Everything a visitor sees is in order: no failed app, no message bar, nothing ignored.
        var settings = new AppSettings { CheckForAppUpdates = false, TourSeen = true, BackgroundSetupDone = true };
        var store = new PackageStore();
        var packages = ListingPackages();
        var iconService = new IconService(http, Path.Combine(RepositoryRoot(), "artifacts", "icon-cache", AppPaths.Flavor.ToString()));
        var icons = new IconLoader(iconService, packages, store);
        using var catalogStream = typeof(App).Assembly.GetManifestResourceStream("Setupwise.catalog.json")!;
        var catalog = CatalogLoader.Load(catalogStream).For(AppPaths.Flavor);
        static string? FakeRegistry(string key, string name) => name switch { "HideFileExt" or "BingSearchEnabled" or "AllowTelemetry" => "0", "Hidden" or "TaskbarEndTask" => "1", _ => null };
        var vm = new MainViewModel(catalog, store, packages, icons, settings, http,
            AppPaths.Features.TweaksPage ? TweakRunner.LoadCatalog() : null, FakeRegistry);
        var window = new MainWindow { DataContext = vm, Width = size.Width, Height = size.Height, WindowBackdropType = WindowBackdropType.None };
        app.MainWindow = window;
        window.Show();
        Wait(vm.InitializeAsync());

        vm.Home.Profiles[0].ToggleCommand.Execute(null);
        vm.Home.Profiles[1].ToggleCommand.Execute(null);
        vm.Search.Query = "code";
        Wait(vm.Search.SearchCommand.ExecuteAsync(null));
        LoadIcons(icons, iconService, store,
        [
            .. catalog.Profiles.SelectMany(p => p.Apps), .. catalog.AppsIn(catalog.Categories[0].Id).Select(a => a.Id),
            .. packages.Installed.Select(p => p.Id), .. packages.SearchResults.Select(p => p.Id),
        ]);

        foreach (var (name, page) in pages(vm))
        {
            vm.SelectedNav = vm.NavItems.First(n => n.Page == page);
            vm.CloseInfoCommand.Execute(null);
            Pump();
            var root = (FrameworkElement)window.Content;
            // Windows makes a window smaller if it does not fit on the screen.
            Assert.Equal((size.Width, size.Height), (Math.Ceiling(root.ActualWidth), Math.Ceiling(root.ActualHeight)));
            var file = path(name);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            SavePng(root, file, scale);
        }
        window.Close();
    }

    private static void LoadIcons(IconLoader loader, IconService service, PackageStore store, IEnumerable<string> ids)
    {
        var items = ids.Distinct(StringComparer.OrdinalIgnoreCase).Select(id => store.Find(id)!).ToList();
        loader.Request(items);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.Elapsed < IconTimeout && items.Any(i => i.Icon is null && !service.IsKnownMissing(i.Id)))
        {
            Pump();
            Thread.Sleep(20);
        }
        foreach (var item in items.Where(i => i.Icon is null))
            Console.WriteLine($"No icon for {item.Id}: the image shows the placeholder.");
    }

    private static FakePackageManager ListingPackages() => new()
    {
        Pinned = [],
        Homepages = new Dictionary<string, Uri> // from "winget show"
        {
            ["Mozilla.Firefox.de"] = new("https://www.mozilla.org/de/firefox/"),
            ["Mozilla.Thunderbird.de"] = new("https://www.thunderbird.net/"),
            ["Opera.Opera"] = new("https://www.opera.com/browsers/opera"),
            ["Opera.OperaGX"] = new("https://www.opera.com/gx"),
        },
        Installed =
        [
            new("Mozilla.Firefox.de", "Mozilla Firefox", "145.0", "146.0"),
            new("VideoLAN.VLC", "VLC media player", "3.0.21", null),
            new("7zip.7zip", "7-Zip", "25.01", null),
            new("Microsoft.PowerToys", "PowerToys", "0.95.1", "0.96.0"),
            new("Notepad++.Notepad++", "Notepad++", "8.8.7", "8.8.8"),
            new("OBSProject.OBSStudio", "OBS Studio", "32.0.1", "32.0.2"),
            new("Valve.Steam", "Steam", "2.10.91.91", null),
            new("Discord.Discord", "Discord", "1.0.9214", null),
            new("Git.Git", "Git", "2.52.0", null),
        ],
        Upgrades =
        [
            new("Mozilla.Firefox.de", "Mozilla Firefox", "145.0", "146.0"),
            new("Microsoft.PowerToys", "PowerToys", "0.95.1", "0.96.0"),
            new("Notepad++.Notepad++", "Notepad++", "8.8.7", "8.8.8"),
            new("OBSProject.OBSStudio", "OBS Studio", "32.0.1", "32.0.2"),
        ],
        SearchResults =
        [
            new("Microsoft.VisualStudioCode", "Microsoft Visual Studio Code", "1.107.0"),
            new("VSCodium.VSCodium", "VSCodium", "1.107.0"),
            new("Anysphere.Cursor", "Cursor", "2.2.0"),
            new("ZedIndustries.Zed", "Zed", "0.217.0"),
        ],
    };
}
