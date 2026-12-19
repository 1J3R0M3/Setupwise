using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.App.Models;
using Setupwise.App.Services;
using Setupwise.App.ViewModels;
using Setupwise.App.Views;
using Setupwise.Core.Background;
using Setupwise.Core.Catalog;
using Setupwise.Core.Icons;
using Setupwise.Core.Packages;
using Setupwise.Core.Selection;
using Setupwise.Core.Winget;

namespace Setupwise.App;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "WPF owns the app's lifetime; the fields are disposed in OnExit.")]
public partial class App : Application
{
    private HttpClient? _http;
    private BackgroundHost? _background;
    private SingleInstance? _instance;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        try
        {
            var startup = StartupArguments.Parse(e.Args);
            var settings = AppSettings.Load();

            // Started by Windows although the user turned the background mode off meanwhile: clean up and leave.
            if (startup.Background && !settings.Background.RunInBackground)
            {
                AutostartService.Apply(false);
                Shutdown();
                return;
            }

            // One Setupwise at a time (R-24): a second start brings the running one to the front.
            _instance = SingleInstance.TryAcquire(waitForPrevious: startup.Restart);
            if (_instance is null && !startup.Restart && SingleInstance.Forward(e.Args))
            {
                Shutdown();
                return;
            }

            Loc.Instance.Load(settings.Language);

            var catalog = LoadCatalog();
            var store = new PackageStore();

            var wingetPath = WingetCli.Locate();
            IPackageManager? packages = wingetPath is null ? null : new WingetCli(wingetPath, new ProcessRunner());
            if (wingetPath is null) AppLog.Write("winget.exe was not found");

            _http = CreateHttpClient();
            var icons = new IconLoader(new IconService(_http, AppPaths.IconCache), packages, store) { Enabled = settings.LoadIcons };

            var tweaks = AppPaths.Features.TweaksPage ? TweakRunner.LoadCatalog() : null;
            var viewModel = new MainViewModel(catalog, store, packages, icons, settings, _http, tweaks);
            var window = new MainWindow { DataContext = viewModel };
            MainWindow = window;
            ThemeService.Apply(window, settings.Theme);

            _background = new BackgroundHost(window, viewModel, settings);
            viewModel.Notifier = _background;
            _instance?.Listen(async args =>
            {
                _background.BringToFront();
                if (StartupArguments.Parse(args).SelectionFile is { } forwarded) await viewModel.OpenSelectionFileAsync(forwarded);
            });
            _background.Start(hidden: startup.Background);
            if (startup.Background) return; // winget is asked later: at the first background check or when the window opens

            if (startup.SelectionFile is { } file) await viewModel.OpenSelectionFileAsync(file);

            await viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            AppLog.Write($"Startup failed: {ex}");
            MessageBox.Show(Loc.F("Error_Unexpected", ex.Message), "Setupwise", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _background?.Dispose();
        _instance?.Dispose();
        _http?.Dispose();
        base.OnExit(e);
    }

    private static AppCatalog LoadCatalog()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Setupwise.catalog.json")
                           ?? throw new InvalidOperationException("The app catalog is missing from the build.");
        var catalog = CatalogLoader.Load(stream);
        foreach (var error in CatalogLoader.Validate(catalog)) AppLog.Write($"Catalog: {error}");
        return catalog.For(AppPaths.Flavor);
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        };
        var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
        // Some vendor sites reject requests without a browser-like user agent.
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (Windows NT 10.0; Win64; x64) Setupwise/{AppPaths.AppVersionText}");
        return http;
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Write($"Unhandled exception: {e.Exception}");
        MessageBox.Show(Loc.F("Error_Unexpected", e.Exception.Message), "Setupwise", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
