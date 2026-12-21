using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Setupwise.App.UiTests;

/// <summary>
/// Starts the real main window with fake data, opens every page and saves a PNG of it.
/// Fails on any exception while building a page (e.g. broken XAML) and on any binding error.
/// </summary>
public partial class ScreenshotTests
{
    private static readonly string OutputDirectory = Path.Combine(RepositoryRoot(), "artifacts", "screenshots");

    [Fact]
    public void Render_every_page_in_both_languages_and_themes()
    {
        Assert.SkipWhen(UpdatesListingImages, "Only the listing images are rendered."); // one WPF Application per process
        RunOnUiThread(RenderAll);
    }

    private static void RunOnUiThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null) throw new InvalidOperationException("Rendering the UI failed.", failure);
    }

    private static void RenderAll()
    {
        // Keep settings, logs and own categories of the test away from the real user profile.
        Environment.SetEnvironmentVariable("SETUPWISE_DATA_DIR", Directory.CreateTempSubdirectory("setupwise-ui-").FullName);
        Directory.CreateDirectory(OutputDirectory);
        var app = CreateApplication();
        var bindingErrors = ListenForBindingErrors();

        CheckThemeSwitching();
        RenderRun(app, "de", ApplicationTheme.Light);
        RenderRun(app, "en", ApplicationTheme.Dark);

        var errors = bindingErrors.Messages.Distinct().Order().ToList();
        File.WriteAllLines(Path.Combine(OutputDirectory, "binding-errors.txt"), errors);
        if (errors.Count > 0)
            throw new InvalidOperationException($"{errors.Count} binding error(s), see binding-errors.txt:\n{string.Join('\n', errors.Take(5))}");
    }

    private static CollectingListener ListenForBindingErrors()
    {
        var listener = new CollectingListener();
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        return listener;
    }

    private static Application CreateApplication()
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));

        // Not "new App()": WPF would run App.OnStartup (real settings, real winget, system
        // language and theme) as soon as the dispatcher runs. Only the resources are needed.
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ThemesDictionary { Theme = ApplicationTheme.Light });
        app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ControlsDictionary());
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/Setupwise;component/Styles/Controls.xaml", UriKind.Absolute),
        });
        return app;
    }

    /// <summary>
    /// The saved theme is applied before the main window is shown (App.OnStartup). A fixed theme there once crashed
    /// every start ("You cannot unwatch a window that is not yet loaded"); switching at runtime must work both ways.
    /// </summary>
    private static void CheckThemeSwitching()
    {
        var window = new FluentWindow { Width = 200, Height = 100, ShowInTaskbar = false };
        ThemeService.Apply(window, ThemeSetting.Light); // like App.OnStartup: not loaded yet
        ThemeService.Apply(window, ThemeSetting.Dark);
        window.Show();
        Pump();
        Assert.True(window.IsLoaded);
        ThemeService.Apply(window, ThemeSetting.System);
        ThemeService.Apply(window, ThemeSetting.Light);
        ThemeService.Apply(window, ThemeSetting.Dark);
        ThemeService.Apply(window, ThemeSetting.System);
        ThemeService.Apply(window, ThemeSetting.Light); // ends unwatched
        Assert.Equal(ApplicationTheme.Light, ApplicationThemeManager.GetAppTheme());
        window.Close();

        var systemFirst = new FluentWindow { Width = 200, Height = 100, ShowInTaskbar = false };
        ThemeService.Apply(systemFirst, ThemeSetting.System); // the default start
        systemFirst.Show();
        Pump();
        ThemeService.Apply(systemFirst, ThemeSetting.Dark);
        Assert.Equal(ApplicationTheme.Dark, ApplicationThemeManager.GetAppTheme());
        systemFirst.Close();
    }

    private static void RenderRun(Application app, string language, ApplicationTheme theme)
    {
        if (File.Exists(AppPaths.CategoriesFile)) File.Delete(AppPaths.CategoriesFile); // every run starts without own categories
        Loc.Instance.Load(language);
        ApplicationThemeManager.Apply(theme, WindowBackdropType.None, true); // like ThemeService

        using var http = new HttpClient();
        // Tour and the card "Notifications and background": own screenshots below.
        var settings = new AppSettings { LoadIcons = false, CheckForAppUpdates = false, TourSeen = true, BackgroundSetupDone = true };
        var store = new PackageStore();
        var packages = new FakePackageManager();
        var icons = new IconLoader(new IconService(http, Path.Combine(Path.GetTempPath(), "setupwise-ui-icons")), packages, store) { Enabled = false };

        using var catalogStream = typeof(App).Assembly.GetManifestResourceStream("Setupwise.catalog.json")!;
        var catalog = CatalogLoader.Load(catalogStream).For(AppPaths.Flavor);

        // Tweak states come from a fake registry (some on, some off): the test never reads the real PC's settings.
        var tweaks = AppPaths.Features.TweaksPage ? TweakRunner.LoadCatalog() : null;
        static string? FakeRegistry(string path, string name) => name switch { "HideFileExt" => "0", "Hidden" or "TaskbarEndTask" => "1", _ => null };
        var vm = new MainViewModel(catalog, store, packages, icons, settings, http, tweaks, FakeRegistry);
        var window = new MainWindow { DataContext = vm, Width = 1200, Height = 820, WindowBackdropType = WindowBackdropType.None };
        app.MainWindow = window;
        window.Show();

        Wait(vm.InitializeAsync());

        // Some realistic state: a profile, a search, running and finished installs, an own category.
        vm.Home.Profiles[0].ToggleCommand.Execute(null);
        vm.Search.Query = "code";
        Wait(vm.Search.SearchCommand.ExecuteAsync(null));
        var vlc = store.Find("VideoLAN.VLC")!;
        var firefox = store.Find("Mozilla.Firefox.de")!;
        var sevenZip = store.Find("7zip.7zip")!;
        firefox.Status = PackageStatus.Running; firefox.StatusText = Loc.T("Status_Updating"); firefox.Progress = 0.4;
        vlc.Status = PackageStatus.Succeeded; vlc.StatusText = Loc.T("Status_Installed");
        sevenZip.Status = PackageStatus.Failed; sevenZip.StatusText = Loc.F("Status_Failed", "0x8A150011");
        vm.Categories.Create(language == "de" ? "PC von Oma" : "Grandma's PC", [firefox, vlc, store.Find("Zoom.Zoom")!]);
        vm.SetChoice(firefox, new AppInstallChoice { Scope = InstallScope.Machine, Mode = InstallMode.Interactive });
        vm.SkipUpdate(store.Updates.Last(u => u != firefox)); // fills "Ignored packages": a skipped version …
        vm.IgnorePackage(store.Installed.First(i => !i.HasUpdate && i.SkippedVersion is null)); // … and an ignored package

        var index = 0;
        foreach (var nav in vm.NavItems.Where(n => !n.IsSeparator && n.Action is null).ToList())
        {
            vm.SelectedNav = nav;
            Pump();
            var name = $"{language}-{theme.ToString().ToLowerInvariant()}-{index++:00}-{Slug(nav.Title)}";
            Save(window, name, full: false);
            Save(window, name + "-full", full: true);
            AssertReadableNames(window, name);
        }

        // Both navigation sections folded in.
        foreach (var header in vm.NavItems.Where(n => n.IsHeader).ToList())
        {
            vm.SelectedNav = header;
            Pump();
        }
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zy-navigation-folded", full: false);
        foreach (var header in vm.NavItems.Where(n => n.IsHeader).ToList())
        {
            vm.SelectedNav = header;
            Pump();
        }

        vm.IsLogOpen = true;
        vm.IsConsoleOpen = true;
        vm.ConsoleInput = "show --id Git.Git";
        vm.ShowInfo(InfoMessage.Success(Loc.T("Result_Done_Title"), Loc.F("Result_Done", 3)));
        vm.SelectedNav = vm.NavItems[1];
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zz-log-and-info", full: false);

        // Another page folds the log into a slim bar (R-22); the bar opens it again.
        vm.SelectedNav = vm.NavItems[0];
        Pump();
        Assert.False(vm.IsLogOpen);
        Assert.True(vm.IsLogMinimized);
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zz-log-folded", full: false);
        vm.RestoreLogCommand.Execute(null);
        Assert.True(vm.IsLogOpen);
        Assert.False(vm.IsLogMinimized);

        // Welcome tour: first step and the right-click step.
        vm.IsLogOpen = false;
        vm.IsConsoleOpen = false;
        vm.CloseInfoCommand.Execute(null);
        vm.Tour.Start();
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zt-tour-1", full: false);
        for (var i = 0; i < 3; i++) vm.Tour.NextCommand.Execute(null);
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zt-tour-4", full: false);
        vm.Tour.CloseCommand.Execute(null);
        Assert.True(settings.TourSeen);

        // Animated intro (R-23): the storyboards must start without errors; closing removes them again …
        vm.Intro.Animate = true;
        vm.Intro.Open();
        Pump();
        vm.Intro.GetStartedCommand.Execute(null);
        Pump();
        // … and the screenshot shows the final state (it cannot show the animation).
        vm.Intro.Animate = false;
        vm.Intro.Open();
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zi-intro", full: false);
        vm.EscapeCommand.Execute(null); // Esc = "Get started"
        Assert.False(vm.Intro.IsOpen);
        Assert.False(vm.Tour.IsOpen);
        vm.Intro.Open();
        vm.Intro.StartTourCommand.Execute(null);
        Assert.False(vm.Intro.IsOpen);
        Assert.True(vm.Tour.IsOpen);
        vm.EscapeCommand.Execute(null); // Esc now leaves the tour
        Assert.False(vm.Tour.IsOpen);

        // Notifications and background (R-24): after the intro of a first start comes the card, with everything off …
        settings.BackgroundSetupDone = false;
        vm.Intro.Open();
        vm.Intro.GetStartedCommand.Execute(null);
        Assert.True(vm.BackgroundSetup.IsOpen);
        Assert.Equal(BackgroundOptions.Off, settings.Background);
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zb-background-setup", full: false);
        // … its switches are the ones of the settings page and are saved right away …
        Assert.Same(vm.Background, vm.Settings.Background);
        vm.Background.RunInBackground = true;
        vm.Background.StartWithWindows = true;
        vm.Background.NotifyUpdates = true;
        vm.Background.SelectedInterval = vm.Background.IntervalOptions.First(o => o.Value == UpdateCheckInterval.Weekly);
        Assert.Equal(new BackgroundOptions { RunInBackground = true, StartWithWindows = true, NotifyUpdates = true, UpdateInterval = UpdateCheckInterval.Weekly },
            settings.Background);
        vm.Background.RunInBackground = false; // no start with Windows without the background mode
        Assert.False(vm.Background.StartWithWindows);
        Assert.False(settings.Background.StartWithWindows);
        // … and Esc closes it for good.
        vm.EscapeCommand.Execute(null);
        Assert.False(vm.BackgroundSetup.IsOpen);
        Assert.True(settings.BackgroundSetupDone);
        vm.BackgroundSetup.OpenIfNeeded();
        Assert.False(vm.BackgroundSetup.IsOpen);
        vm.SelectedNav = vm.NavItems.First(n => n.Page == vm.Settings);
        Pump();
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zb-background-settings", full: true);

        // Update notifications: only while the window is not on screen, and every app only once.
        var notifier = new FakeNotifier();
        vm.Notifier = notifier;
        vm.Background.NotifyUpdates = false;
        settings.KnownUpdates = [];
        Wait(vm.CheckForUpdatesAsync());
        Assert.Empty(notifier.Shown); // turned off
        vm.Background.NotifyUpdates = true;
        notifier.Visible = true;
        Wait(vm.CheckForUpdatesAsync());
        Assert.Empty(notifier.Shown); // the user sees the list anyway: those updates count as known
        Assert.Equal(store.Updates.Count, settings.KnownUpdates.Count);
        settings.KnownUpdates = [];
        notifier.Visible = false;
        Wait(vm.CheckForUpdatesAsync());
        var notification = Assert.Single(notifier.Shown);
        Assert.Equal(store.Updates.Count == 1 ? Loc.T("Notify_Update_Title") : Loc.F("Notify_Updates_Title", store.Updates.Count), notification.Title);
        Assert.Contains(store.Updates[0].Name, notification.Text, StringComparison.Ordinal);
        Wait(vm.CheckForUpdatesAsync());
        Assert.Single(notifier.Shown); // nothing new: quiet
        notification.Clicked?.Invoke();
        Assert.Same(vm.Updates, vm.CurrentPage);
        Assert.NotNull(settings.LastUpdateCheck);
        vm.Background.NotifyUpdates = false;

        // Right-click menu: an update with its one-off options, an app that failed, an app that is not installed.
        var update = firefox;
        update.Status = PackageStatus.None;
        Assert.True(update.HasUpdate);
        var notInstalled = store.Find("Zoom.Zoom")!;
        Assert.False(notInstalled.IsInstalled);
        SaveContextMenu(window, update, Loc.T("Menu_UpdateWith"), $"{language}-{theme.ToString().ToLowerInvariant()}-zc-menu-update");
        SaveContextMenu(window, sevenZip, Loc.T("Menu_Retry"), $"{language}-{theme.ToString().ToLowerInvariant()}-zc-menu-failed");
        SaveContextMenu(window, notInstalled, Loc.T("Menu_Remember"), $"{language}-{theme.ToString().ToLowerInvariant()}-zc-menu-remember");

        // Installed apps (R-21): filter, then uninstall one (the confirmation is answered with yes).
        vm.Confirm = (_, _, _) => Task.FromResult(true);
        vm.SelectedNav = vm.NavItems.First(n => n.Page == vm.Installed);
        vm.Installed.Filter = "zip";
        Pump();
        Assert.Equal([sevenZip], vm.Installed.Items);
        Save(window, $"{language}-{theme.ToString().ToLowerInvariant()}-zm-installed-filter", full: false);
        Wait(vm.UninstallAsync([sevenZip]));
        Assert.False(sevenZip.IsInstalled);
        Assert.DoesNotContain(sevenZip, store.Installed);
        Assert.Empty(vm.Installed.Items);
        vm.Installed.Filter = string.Empty;
        Assert.Equal(store.Installed, vm.Installed.Items);
        Wait(vm.ReinstallAsync(vlc, clean: true));
        Assert.True(vlc.IsInstalled);
        Assert.Contains(vlc, vm.Installed.Items);

        // "Installs are done" only when asked for and when the window is not in front (R-24).
        var shownBefore = notifier.Shown.Count;
        Wait(vm.RepairAsync(vlc));
        Assert.Equal(shownBefore, notifier.Shown.Count);
        vm.Background.NotifyRunFinished = true;
        notifier.Active = true;
        Wait(vm.RepairAsync(vlc));
        Assert.Equal(shownBefore, notifier.Shown.Count);
        notifier.Active = false;
        Wait(vm.RepairAsync(vlc));
        Assert.Equal(shownBefore + 1, notifier.Shown.Count);
        vm.Background.NotifyRunFinished = false;

        window.Close();
    }

    /// <summary>Opens the app's right-click menu and one of its submenus, and saves both.</summary>
    private static void SaveContextMenu(Window window, PackageItem item, string submenu, string name)
    {
        var menu = new ContextMenu { PlacementTarget = window, Placement = System.Windows.Controls.Primitives.PlacementMode.Center };
        Assert.True(PackageContextMenu.Fill(menu, item));
        menu.IsOpen = true;
        Pump();
        SaveElement(menu, name);

        var parent = menu.Items.OfType<System.Windows.Controls.MenuItem>().Single(m => Equals(m.Header, submenu));
        parent.IsSubmenuOpen = true;
        Pump();
        var popup = FindDescendants<System.Windows.Controls.Primitives.Popup>(parent).First();
        SaveElement((FrameworkElement)popup.Child, name + "-sub");
        parent.IsSubmenuOpen = false;
        menu.IsOpen = false;
        Pump();
    }

    /// <summary>Saves the window content, or with <paramref name="full"/> the whole scrollable page.</summary>
    private static void Save(Window window, string name, bool full)
    {
        var root = (FrameworkElement)window.Content;
        FrameworkElement target = root;
        if (full)
        {
            // Only the page's own scroll area – the navigation list scrolls too.
            var page = (FrameworkElement)window.FindName("PageHost");
            var scroll = FindDescendants<ScrollViewer>(page).FirstOrDefault(s => s.Content is FrameworkElement { ActualHeight: > 0 } && s.ScrollableHeight > 0);
            if (scroll?.Content is not FrameworkElement content) return; // page fits on screen
            target = content;
        }
        SaveElement(target, name);
    }

    private static void SaveElement(FrameworkElement target, string name) =>
        SavePng(target, Path.Combine(OutputDirectory, name + ".png"), scale: 1);

    private static void SavePng(FrameworkElement target, string path, double scale)
    {
        var width = Math.Max(1, (int)Math.Ceiling(target.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(target.ActualHeight));
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var background = Application.Current.TryFindResource("ApplicationBackgroundBrush") as Brush ?? Brushes.White;
            dc.DrawRectangle(background, null, new Rect(0, 0, width, height));
            dc.DrawRectangle(new VisualBrush(target) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top },
                null, new Rect(0, 0, width, height));
        }

        var bitmap = new RenderTargetBitmap((int)Math.Round(width * scale), (int)Math.Round(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>What a screen reader gets for the page: no class names, and a name for every switch, choice and text box.</summary>
    private static void AssertReadableNames(Window window, string page)
    {
        var problems = new List<string>();
        void Visit(AutomationPeer peer)
        {
            var name = peer.GetName();
            var type = peer.GetAutomationControlType();
            if (name.StartsWith("Setupwise.", StringComparison.Ordinal)) problems.Add($"{type} reads a class name: {name}");
            // A choice (ComboBox) carries the name itself, not the hidden text box in its template.
            if (name.Length == 0 && peer is UIElementAutomationPeer { Owner: ToggleSwitch or ComboBox or CheckBox or System.Windows.Controls.TextBox { TemplatedParent: not ComboBox } })
                problems.Add($"{type} has no name");
            peer.ResetChildrenCache(); // or it still knows the previous page
            foreach (var child in peer.GetChildren() ?? []) Visit(child);
        }
        Visit(UIElementAutomationPeer.CreatePeerForElement(window));
        Assert.True(problems.Count == 0, $"{page}: {string.Join("; ", problems.Distinct())}");
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in FindDescendants<T>(child)) yield return nested;
        }
    }

    private static void Wait(Task task)
    {
        var watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed < TimeSpan.FromSeconds(30)) Pump();
        task.GetAwaiter().GetResult();
    }

    /// <summary>Lets WPF finish layout, bindings and rendering.</summary>
    private static void Pump()
    {
        for (var i = 0; i < 3; i++)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }
    }

    private static string Slug(string text) =>
        new string(text.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Setupwise.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (Setupwise.slnx) not found.");
    }

    /// <summary>Records notifications instead of showing them.</summary>
    private sealed class FakeNotifier : IAppNotifier
    {
        public bool Visible { get; set; }
        public bool Active { get; set; }
        public List<AppNotification> Shown { get; } = [];
        public bool IsWindowVisible => Visible || Active;
        public bool IsWindowActive => Active;
        public void Show(AppNotification notification) => Shown.Add(notification);
    }

    private sealed class CollectingListener : TraceListener
    {
        public List<string> Messages { get; } = [];
        public override void Write(string? message) { }
        public override void WriteLine(string? message)
        {
            if (message is not null) Messages.Add(message);
        }
    }
}
