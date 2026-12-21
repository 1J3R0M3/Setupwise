using System.Collections.ObjectModel;
using System.Net.Http;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.App.Models;
using Setupwise.App.Services;
using Setupwise.Core.Background;
using Setupwise.Core.Catalog;
using Setupwise.Core.Packages;
using Setupwise.Core.Updates;
using Setupwise.Core.Winget;
using Wpf.Ui.Controls;

namespace Setupwise.App.ViewModels;

public sealed partial class NavItem : ObservableObject
{
    private readonly string? _title;
    private readonly SymbolRegular _symbol;

    public NavItem(PageViewModel page)
    {
        Page = page;
        // Keep the navigation in sync when a page is renamed (own categories).
        page.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PageViewModel.Title)) OnPropertyChanged(nameof(Title));
        };
    }

    public NavItem(PageViewModel page, string group, bool visible) : this(page)
    {
        Group = group;
        IsVisible = visible;
    }

    private NavItem(string? title, SymbolRegular symbol)
    {
        Page = null!;
        _title = title;
        _symbol = symbol;
    }

    /// <summary>Creates a divider line in the navigation list.</summary>
    public static NavItem Separator() => new(null, SymbolRegular.Empty) { IsSeparator = true };

    /// <summary>An entry that runs an action instead of showing a page.</summary>
    public static NavItem ForAction(string title, SymbolRegular symbol, Action action) => new(title, symbol) { Action = action };

    /// <summary>A section title that folds the entries of its <paramref name="group"/> in and out when clicked.</summary>
    public static NavItem ForHeader(string title, string group, bool expanded, Action<NavItem> toggle)
    {
        var header = new NavItem(title, SymbolRegular.Empty) { IsHeader = true, Group = group, IsExpanded = expanded };
        header.Action = () => toggle(header);
        return header;
    }

    public PageViewModel Page { get; }
    public bool IsSeparator { get; private init; }
    public bool IsHeader { get; private init; }
    public Action? Action { get; private set; }
    public string Title => Page?.Title ?? _title ?? string.Empty;
    public SymbolRegular Symbol => IsHeader ? (IsExpanded ? SymbolRegular.ChevronDown16 : SymbolRegular.ChevronRight16) : Page?.Symbol ?? _symbol;

    /// <summary>The foldable section this entry belongs to, if any.</summary>
    public string? Group { get; init; }

    /// <summary>For headers: whether the section is unfolded.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Symbol))]
    public partial bool IsExpanded { get; set; }

    /// <summary>False while the entry's section is folded in.</summary>
    [ObservableProperty]
    public partial bool IsVisible { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBadge))]
    public partial int BadgeCount { get; set; }

    public bool HasBadge => BadgeCount > 0;

    /// <summary>Screen readers read this for list items.</summary>
    public override string ToString() => Title;
}

public sealed partial class MainViewModel : ObservableObject, IPackageActions
{
    private const int MaxLogLines = 1000;

    private readonly PackageStore _store;
    private readonly IPackageManager? _packages;
    private readonly IconLoader _icons;
    private readonly AppSettings _settings;
    private readonly HttpClient _http;
    private readonly NavItem _selectionNav;
    private readonly NavItem _updatesNav;
    private readonly NavItem _skippedNav;
    private readonly NavItem _installedNav;
    private readonly NavItem _newCategoryNav;
    private readonly NavItem _ownCategoriesHeader;
    private readonly UserCategoriesService _categories;
    private CancellationTokenSource? _queueCancellation;
    private CancellationTokenSource? _consoleCancellation;
    private NavItem? _pageNav; // navigation entry of the page that is shown
    private bool _navActionPending;

    /// <param name="tweaks">Windows tweaks; null hides the page. Applied only where the build allows it (R-19, R-25).</param>
    /// <param name="readRegistry">Reads registry values for the tweak states (the UI test passes a fake).</param>
    public MainViewModel(AppCatalog catalog, PackageStore store, IPackageManager? packages, IconLoader icons, AppSettings settings, HttpClient http,
        Core.Tweaks.TweakCatalog? tweaks = null, Func<string, string, string?>? readRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _store = store;
        _packages = packages;
        _icons = icons;
        _settings = settings;
        _http = http;

        foreach (var app in catalog.Apps)
        {
            var item = store.GetOrCreate(app.Id, app.Name.Get(Loc.Instance.Culture));
            item.Description = app.Description?.Get(Loc.Instance.Culture);
            item.Homepage = app.Homepage;
            item.Cost = app.Cost;
        }
        foreach (var item in store.All) ApplyChoice(item);
        store.ItemCreated += (_, item) => ApplyChoice(item);

        _categories = new UserCategoriesService(store, AppPaths.CategoriesFile);
        _categories.Load();
        _categories.Added += (_, category) => AddCategoryNav(category, select: true);
        _categories.Removed += (_, category) => RemoveCategoryNav(category);

        Home = new HomeViewModel(catalog, store, ShowInfo);
        Selection = new SelectionViewModel(store, _categories);
        Search = new SearchViewModel(packages, store, icons);
        Updates = new UpdatesViewModel(store, RefreshInstalledAsync);
        Skipped = new IgnoredPackagesViewModel(store, ResetSkippedUpdatesAsync);
        Installed = new InstalledViewModel(store, RefreshInstalledAsync, UninstallAsync);
        Background = new BackgroundOptionsViewModel(settings, AppPaths.Features.Autostart);
        BackgroundSetup = new BackgroundSetupViewModel(settings, Background);
        Settings = new SettingsViewModel(settings, icons, (packages as WingetCli)?.ExecutablePath, ShowInfo, ResetSkippedUpdatesAsync, Background);

        _selectionNav = new NavItem(Selection);
        _updatesNav = new NavItem(Updates);
        _skippedNav = new NavItem(Skipped);
        _installedNav = new NavItem(Installed);
        NavItems.Add(new NavItem(Home));
        NavItems.Add(_selectionNav);
        NavItems.Add(new NavItem(Search));
        NavItems.Add(_updatesNav);
        NavItems.Add(_skippedNav);
        NavItems.Add(_installedNav);
        NavItem? tweaksNav = null;
        if (tweaks is not null)
        {
            Tweaks = new TweaksViewModel(tweaks, readRegistry ?? TweakRunner.ReadRegistry, ShowInfo, AppPaths.Features.TweaksApply, SettingsLauncher.Open);
            tweaksNav = new NavItem(Tweaks);
            NavItems.Add(tweaksNav);
        }
        UpdateIgnored();

        // Two foldable sections, so the list stays short with many categories (state is remembered).
        var catalogExpanded = !settings.CollapsedNavGroups.Contains(CatalogGroup);
        var catalogHeader = NavItem.ForHeader(Loc.T("Nav_Categories"), CatalogGroup, catalogExpanded, ToggleNavGroup);
        NavItems.Add(catalogHeader);
        foreach (var category in catalog.Categories)
        {
            var page = new CategoryViewModel(category, store, catalog.AppsIn(category.Id).Select(a => store.GetOrCreate(a.Id, a.Name.Get(Loc.Instance.Culture))));
            NavItems.Add(new NavItem(page, CatalogGroup, catalogExpanded));
        }
        var ownExpanded = !settings.CollapsedNavGroups.Contains(OwnGroup);
        _ownCategoriesHeader = NavItem.ForHeader(Loc.T("Nav_OwnCategories"), OwnGroup, ownExpanded, ToggleNavGroup);
        NavItems.Add(_ownCategoriesHeader);
        _newCategoryNav = NavItem.ForAction(Loc.T("Nav_NewCategory"), SymbolRegular.FolderAdd24, () => _categories.CreateInteractively([]));
        _newCategoryNav.IsVisible = ownExpanded;
        NavItems.Add(_newCategoryNav);
        foreach (var category in _categories.Categories) AddCategoryNav(category, select: false);
        NavItems.Add(NavItem.Separator());
        NavItems.Add(new NavItem(Settings));

        store.SelectionChanged += (_, _) => OnSelectionChanged();
        AppLog.LineWritten += OnLogLine;
        SelectedNav = NavItems[0];
        OnSelectionChanged();
        PackageActions.Current = this;

        // Each step shows the page it talks about.
        var homeNav = NavItems[0];
        var firstCategory = NavItems.FirstOrDefault(n => n.Page is CategoryViewModel);
        void ShowCategory()
        {
            SetNavGroupExpanded(catalogHeader, true);
            SelectedNav = firstCategory ?? homeNav;
        }
        Tour = new TourViewModel(
        [
            new("Welcome", SymbolRegular.HandWave24, () => SelectedNav = homeNav),
            new("Profiles", SymbolRegular.Star24, () => SelectedNav = homeNav),
            new("Categories", SymbolRegular.CheckboxChecked24, ShowCategory),
            new("RightClick", SymbolRegular.CursorClick24, ShowCategory),
            new("Selection", SymbolRegular.TaskListSquareLtr24, () => SelectedNav = _selectionNav),
            new("Install", SymbolRegular.ArrowDownload24, () => SelectedNav = _selectionNav),
            new("Updates", SymbolRegular.ArrowSync24, () => SelectedNav = _updatesNav),
            .. tweaksNav is null || !AppPaths.Features.TweaksApply ? Array.Empty<TourStep>() : [new TourStep("Tweaks", SymbolRegular.Options24, () => SelectedNav = tweaksNav)],
            new("Done", SymbolRegular.CheckmarkCircle24, () => SelectedNav = homeNav),
        ], () =>
        {
            _settings.TourSeen = true;
            _settings.Save();
            BackgroundSetup.OpenIfNeeded();
        });
        Home.StartTourCommand = Tour.StartCommand;
        Home.BrowseCommand = new RelayCommand(ShowCategory);
        Home.ShowSelectionCommand = new RelayCommand(() => SelectedNav = _selectionNav);
        Home.ShowUpdatesCommand = new RelayCommand(() => SelectedNav = _updatesNav);
        Settings.StartTourCommand = Tour.StartCommand;

        // The animated intro opens exactly when the tour used to start by itself: on the very first start.
        Intro = new IntroViewModel(AppPaths.Features, Tour.Start, () =>
        {
            _settings.TourSeen = true;
            _settings.Save();
            BackgroundSetup.OpenIfNeeded();
        });
        Settings.StartIntroCommand = Intro.OpenCommand;
        // First start: intro (then tour), then the card "Notifications and background". After an update from a
        // version without that card it shows once on its own.
        if (!settings.TourSeen) Intro.Open();
        else BackgroundSetup.OpenIfNeeded();
    }

    /// <summary>Switches for running in the background and notifications (R-24), shared by the card and the settings.</summary>
    public BackgroundOptionsViewModel Background { get; }

    /// <summary>The one-time card "Notifications and background" (R-24).</summary>
    public BackgroundSetupViewModel BackgroundSetup { get; }

    /// <summary>Shows Windows notifications; null in the UI test (then nothing is ever notified).</summary>
    public IAppNotifier? Notifier { get; set; }

    /// <summary>Shows the Updates page (e.g. after a click on an update notification).</summary>
    public void ShowUpdates() => SelectedNav = _updatesNav;

    public TourViewModel Tour { get; }
    public IntroViewModel Intro { get; }

    /// <summary>Esc closes whichever overlay is open: the intro ("Get started") or the tour ("Skip").</summary>
    [RelayCommand]
    private void Escape()
    {
        if (Intro.IsOpen) Intro.GetStartedCommand.Execute(null);
        else if (Tour.IsOpen) Tour.CloseCommand.Execute(null);
        else BackgroundSetup.DoneCommand.Execute(null);
    }

    public UserCategoriesService Categories => _categories;
    public HomeViewModel Home { get; }
    public SelectionViewModel Selection { get; }
    public SearchViewModel Search { get; }
    public UpdatesViewModel Updates { get; }
    public IgnoredPackagesViewModel Skipped { get; }

    /// <summary>Null in the Store build.</summary>
    public TweaksViewModel? Tweaks { get; }
    public InstalledViewModel Installed { get; }
    public SettingsViewModel Settings { get; }

    public ObservableCollection<NavItem> NavItems { get; } = [];

    [ObservableProperty]
    public partial NavItem? SelectedNav { get; set; }

    [ObservableProperty]
    public partial PageViewModel? CurrentPage { get; set; }

    partial void OnSelectedNavChanged(NavItem? value)
    {
        if (value is null || value.IsSeparator || value.Action is not null)
        {
            // Separators, section headers and actions are not pages; go back to the page that was shown. Switching back
            // right here, while the ListBox is still handling the click, made it re-apply its own
            // selection – the action then ran twice ("New category" dialog opened again).
            if (_navActionPending) return;
            _navActionPending = true;
            var action = value?.Action;
            void Run()
            {
                try
                {
                    SelectedNav = _pageNav;
                    action?.Invoke();
                }
                finally
                {
                    _navActionPending = false;
                }
            }
            if (Application.Current?.Dispatcher is { } dispatcher) dispatcher.BeginInvoke(Run);
            else Run();
            return;
        }
        // An open log (and console) folds into a slim bar when another page is picked, so it does not cover every
        // page (R-22). One click on the bar opens it again.
        if (_pageNav is not null && _pageNav != value && IsLogOpen)
        {
            IsLogOpen = false;
            IsLogMinimized = true;
        }
        _pageNav = value;
        CurrentPage = value.Page;
        _icons.Request(value.Page.VisiblePackages);
    }

    // ---------- Foldable navigation sections ----------

    private const string CatalogGroup = "catalog";
    private const string OwnGroup = "own";

    private void ToggleNavGroup(NavItem header) => SetNavGroupExpanded(header, !header.IsExpanded);

    private void SetNavGroupExpanded(NavItem header, bool expanded)
    {
        if (header.IsExpanded == expanded) return;
        header.IsExpanded = expanded;
        foreach (var item in NavItems.Where(n => !n.IsHeader && n.Group == header.Group)) item.IsVisible = expanded;

        var collapsed = _settings.CollapsedNavGroups;
        collapsed.RemoveAll(g => g == header.Group);
        if (!expanded && header.Group is not null) collapsed.Add(header.Group);
        _settings.Save();
    }

    // ---------- Own categories ----------

    private void AddCategoryNav(CustomCategoryViewModel category, bool select)
    {
        // Own categories are listed right after the "New category" entry, in creation order.
        if (select) SetNavGroupExpanded(_ownCategoriesHeader, true); // show the new category
        var index = NavItems.IndexOf(_newCategoryNav) + 1;
        while (index < NavItems.Count && NavItems[index].Page is CustomCategoryViewModel) index++;
        var nav = new NavItem(category, OwnGroup, _ownCategoriesHeader.IsExpanded);
        NavItems.Insert(index, nav);
        if (select) SelectedNav = nav;
    }

    private void RemoveCategoryNav(CustomCategoryViewModel category)
    {
        var nav = NavItems.FirstOrDefault(n => n.Page == category);
        if (nav is null) return;
        if (SelectedNav == nav) SelectedNav = NavItems[0];
        NavItems.Remove(nav);
    }

    // ---------- Selection summary & install queue ----------

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand), nameof(RunConsoleCommand))]
    public partial bool IsRunning { get; set; }

    [ObservableProperty]
    public partial string SelectionText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusText { get; set; } = Loc.T("Bar_Ready");

    [ObservableProperty]
    public partial double OverallProgress { get; set; }

    [ObservableProperty]
    public partial bool IsBusyIndicatorVisible { get; set; }

    private bool CanInstall => CanRun && _store.Selected.Count > 0;

    public bool CanRun => !IsRunning && !IsConsoleRunning && _packages is not null;

    public InstallOptions DefaultOptions => _settings.Install;

    private void OnSelectionChanged()
    {
        var count = _store.Selected.Count;
        var updates = _store.Selected.Count(i => i.HasUpdate);
        SelectionText = count == 0 ? Loc.T("Bar_NothingSelected")
            : count == 1 && updates == 0 ? Loc.T("Bar_SelectedOne")
            : updates == 1 ? Loc.F("Bar_SelectedWithUpdate", count)
            : updates > 1 ? Loc.F("Bar_SelectedWithUpdates", count, updates)
            : Loc.F("Bar_Selected", count);
        _selectionNav.BadgeCount = count;
        InstallCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanInstall))]
    private Task InstallAsync() => RunQueueAsync(_store.Selected.Select(i => new QueueEntry(i, i.Kind)).ToList(), OptionsFor);

    public async Task RunNowAsync(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!CanRun) return;
        await RunQueueAsync([new(item, item.Kind)], OptionsFor);
    }

    public async Task RetryAsync(PackageItem item, RetryVariant variant)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!CanRun) return;
        // A failed uninstall or repair is retried as such; otherwise install or update, whatever fits now.
        var kind = item.LastKind is OperationKind.Uninstall or OperationKind.Repair && item.Status == PackageStatus.Failed
            ? item.LastKind.Value
            : item.Kind;
        AppLog.Write($"Running {item.Name} ({item.Id}) once with extra options: {kind}, {variant}");
        await RunQueueAsync([new(item, kind)], i => RetryVariants.Apply(OptionsFor(i), variant));
    }

    public async Task UninstallAsync(IReadOnlyList<PackageItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var installed = items.Where(i => i.IsInstalled).Distinct().ToList();
        if (installed.Count == 0 || !CanRun) return;

        var message = installed.Count == 1
            ? Loc.F("Uninstall_ConfirmOne", installed[0].Name)
            : Loc.F("Uninstall_ConfirmMany", installed.Count, string.Join(Environment.NewLine, installed.Take(12).Select(i => "• " + i.Name))
                + (installed.Count > 12 ? Environment.NewLine + "…" : string.Empty));
        if (!await Confirm(Loc.T("Uninstall_ConfirmTitle"), message, Loc.T("Menu_Uninstall"))) return;

        await RunQueueAsync(installed.Select(i => new QueueEntry(i, OperationKind.Uninstall)).ToList(), OptionsFor);
    }

    public async Task ReinstallAsync(PackageItem item, bool clean)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!CanRun) return;
        if (clean)
        {
            if (!await Confirm(Loc.T("Reinstall_ConfirmTitle"), Loc.F("Reinstall_ConfirmClean", item.Name), Loc.T("Reinstall_ConfirmButton"))) return;
            await RunQueueAsync([new(item, OperationKind.Uninstall), new(item, OperationKind.Install)], OptionsFor);
        }
        else
        {
            // --force runs the installer even though winget sees the app as installed.
            await RunQueueAsync([new(item, OperationKind.Install)], i => OptionsFor(i) with { Force = true });
        }
    }

    public async Task RepairAsync(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!CanRun) return;
        await RunQueueAsync([new(item, OperationKind.Repair)], OptionsFor);
    }

    public Task ShowDetailsAsync(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!CanRun) return Task.CompletedTask;
        IsConsoleOpen = true;
        return RunConsoleArgumentsAsync(["show", "--id", item.Id, "--exact", "--source", WingetArguments.Source]);
    }

    /// <summary>Asks before something that cannot be undone. The UI test replaces it, so no dialog blocks it.</summary>
    public Func<string, string, string, Task<bool>> Confirm { get; set; } = ConfirmWithDialogAsync;

    private static async Task<bool> ConfirmWithDialogAsync(string title, string message, string action)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = action,
            CloseButtonText = Loc.T("Dialog_Cancel"),
        };
        return await box.ShowDialogAsync() == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }

    public bool CanUnlockHashOverride => AppPaths.Features.SelfElevation;

    /// <summary>The settings plus what the user chose for this app in its context menu.</summary>
    private InstallOptions OptionsFor(PackageItem item) => item.Choice?.ApplyTo(_settings.Install) ?? _settings.Install;

    public void SetChoice(PackageItem item, AppInstallChoice choice)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(choice);
        if (choice.IsEmpty) _settings.AppChoices.Remove(item.Id);
        else _settings.AppChoices[item.Id] = choice;
        _settings.Save();
        item.Choice = choice.IsEmpty ? null : choice;
        AppLog.Write($"{item.Name} ({item.Id}): install for {choice.Scope?.ToString() ?? "setting"}, mode {choice.Mode?.ToString() ?? "setting"}");
    }

    private void ApplyChoice(PackageItem item) => item.Choice = _settings.AppChoices.GetValueOrDefault(item.Id);

    /// <summary>One step of a run: an app and what to do with it.</summary>
    private readonly record struct QueueEntry(PackageItem Item, OperationKind Kind);

    private async Task RunQueueAsync(List<QueueEntry> queue, Func<PackageItem, InstallOptions> optionsFor)
    {
        if (_packages is null || queue.Count == 0) return;
        using var cancellation = new CancellationTokenSource();
        _queueCancellation = cancellation;
        IsRunning = true;
        IsLogOpen = true;
        OverallProgress = 0;
        Info = SystemActions.IsAdministrator ? null : InfoMessage.Info(Loc.T("Bar_Install"), Loc.T("Result_AdminHint"));

        foreach (var (item, _) in queue)
        {
            item.Status = PackageStatus.Queued;
            item.StatusText = Loc.T("Status_Queued");
            item.Progress = null;
        }

        int succeeded = 0, failed = 0;
        var reboot = false;
        var hashMismatch = false;
        var inUse = false;
        var done = new List<QueueEntry>();
        var failedItems = new HashSet<PackageItem>();
        AppLog.Write($"Starting {queue.Count} operation(s)");

        for (var i = 0; i < queue.Count; i++)
        {
            var (item, kind) = queue[i];
            // "Uninstall and reinstall": no install after a failed uninstall.
            if (cancellation.IsCancellationRequested || failedItems.Contains(item))
            {
                if (!failedItems.Contains(item))
                {
                    item.Status = PackageStatus.None;
                    item.StatusText = null;
                }
                continue;
            }

            var index = i;
            item.LastKind = kind;
            item.Status = PackageStatus.Running;
            item.StatusText = Loc.T(kind switch
            {
                OperationKind.Upgrade => "Status_Updating",
                OperationKind.Uninstall => "Status_Uninstalling",
                OperationKind.Repair => "Status_Repairing",
                _ => "Status_Installing",
            });
            StatusText = Loc.F("Bar_Progress", i + 1, queue.Count, item.Name);
            AppLog.Write($"▶ {item.Name} ({item.Id}): {kind}");

            var progress = new Progress<OperationProgress>(p =>
            {
                item.Progress = p.Fraction;
                OverallProgress = (index + (p.Fraction ?? 0)) / queue.Count;
            });

            var result = await _packages.RunAsync(item.Id, kind, optionsFor(item), progress, line => AppLog.Write("    " + line), cancellation.Token);
            hashMismatch |= result.Outcome == OperationOutcome.HashMismatch;
            inUse |= result.Outcome == OperationOutcome.AppInUse;

            item.Progress = null;
            item.Status = result.IsSuccess ? PackageStatus.Succeeded : PackageStatus.Failed;
            item.StatusText = DescribeOutcome(result, kind);
            AppLog.Write($"{(result.IsSuccess ? "✔" : "✖")} {item.Name}: {item.StatusText} ({WingetExitCodes.ToHex(result.ExitCode)})");

            if (result.IsSuccess)
            {
                succeeded++;
                reboot |= result.Outcome == OperationOutcome.RebootRequired;
                done.Add(queue[i]);
            }
            else
            {
                failedItems.Add(item);
                if (result.Outcome != OperationOutcome.Cancelled) failed++;
            }
            OverallProgress = (double)(i + 1) / queue.Count;
        }

        // Only now, so the cards stay visible while the queue runs. What stays selected
        // afterwards are exactly the apps that failed or were skipped – ready to retry.
        foreach (var (item, kind) in done)
        {
            item.IsSelected = false;
            if (kind == OperationKind.Uninstall) _store.MarkUninstalled(item);
            else if (kind != OperationKind.Repair) _store.MarkInstalled(item);
        }

        var skipped = queue.Count - succeeded - failed;
        var doneKey = queue.All(e => e.Kind == OperationKind.Uninstall) ? "Result_DoneUninstall"
            : queue.All(e => e.Kind is OperationKind.Install or OperationKind.Upgrade) ? "Result_Done"
            : "Result_DoneOther";
        Info = cancellation.IsCancellationRequested
            ? InfoMessage.Warning(Loc.T("Result_Cancelled_Title"), Loc.F("Result_Cancelled", succeeded, skipped))
            : failed > 0
                ? InfoMessage.Warning(Loc.T("Result_Errors_Title"), Loc.F("Result_Errors", succeeded, failed))
                : InfoMessage.Success(Loc.T("Result_Done_Title"), Loc.F(doneKey, succeeded) + (reboot ? " " + Loc.T("Result_Reboot") : string.Empty));
        if (inUse) Info = InfoMessage.Warning(Loc.T("Result_InUseTitle"), Loc.T("Result_InUseText"));
        if (hashMismatch)
        {
            Info = new InfoMessage(InfoKind.Warning, Loc.T("Result_HashTitle"), Loc.T("Result_HashText"),
                Loc.T("Nav_Settings"), () => SelectedNav = NavItems.First(n => n.Page == Settings));
        }
        AppLog.Write($"Finished: {succeeded} succeeded, {failed} failed, {skipped} skipped");

        // Only if the user asked for it, and only when they are not looking at the window anyway (R-24).
        if (_settings.Background.NotifyRunFinished && Notifier is { IsWindowActive: false } notifier && Info is { } summary)
            notifier.Show(new AppNotification(summary.Title, summary.Text));

        _updatesNav.BadgeCount = _store.Updates.Count;
        _queueCancellation = null;
        IsRunning = false;
        StatusText = Loc.T("Bar_Ready");
        OnSelectionChanged();

        // Uninstalling or reinstalling changes versions and the list of installed apps: ask winget again.
        if (done.Any(e => e.Kind is OperationKind.Uninstall or OperationKind.Repair) || done.Any(e => optionsFor(e.Item).Force))
            await RefreshInstalledAsync();
    }

    [RelayCommand]
    private void Cancel()
    {
        _queueCancellation?.Cancel();
        StatusText = Loc.T("Bar_Cancelling");
    }

    private static string DescribeOutcome(OperationResult result, OperationKind kind) => result.Outcome switch
    {
        OperationOutcome.Succeeded => Loc.T(kind switch
        {
            OperationKind.Upgrade => "Status_Updated",
            OperationKind.Uninstall => "Status_Uninstalled",
            OperationKind.Repair => "Status_Repaired",
            _ => "Status_Installed",
        }),
        OperationOutcome.NotSupported => Loc.T("Status_NotSupported"),
        OperationOutcome.AlreadyInstalled => Loc.T("Status_AlreadyInstalled"),
        OperationOutcome.NoApplicableUpgrade => Loc.T("Status_UpToDate"),
        OperationOutcome.RebootRequired => Loc.T("Status_Reboot"),
        OperationOutcome.NotFound => Loc.T("Status_NotFound"),
        OperationOutcome.HashMismatch => Loc.T("Status_HashMismatch"),
        OperationOutcome.DownloadFailed => Loc.T("Status_DownloadFailed"),
        OperationOutcome.AppInUse => Loc.T("Status_InUse"),
        OperationOutcome.Pinned => Loc.T("Status_Pinned"),
        OperationOutcome.Cancelled => Loc.T("Status_Cancelled"),
        _ => Loc.F("Status_Failed", WingetExitCodes.ToHex(result.ExitCode)),
    };

    // ---------- Startup: installed apps, winget check, app updates ----------

    /// <summary>Opens a *.setupwise file passed on the command line (e.g. by double-click).</summary>
    public async Task OpenSelectionFileAsync(string path)
    {
        if (await Home.ImportFileAsync(path)) SelectedNav = _selectionNav;
    }

    /// <summary>Reads winget's state once; later calls return the same task (a hidden start does it only when needed).</summary>
    public Task InitializeAsync() => _initialization ??= InitializeCoreAsync();

    private Task? _initialization;

    private async Task InitializeCoreAsync()
    {
        if (_packages is null)
        {
            Info = new InfoMessage(InfoKind.Error, Loc.T("Winget_Missing_Title"), Loc.T("Winget_Missing"),
                Loc.T("Winget_OpenStore"), () => SystemActions.Open(AppPaths.AppInstallerStoreUrl));
            return;
        }

        if (_packages is WingetCli cli)
        {
            Settings.WingetVersion = await cli.GetVersionAsync();
            AppLog.Write($"Setupwise {AppPaths.AppVersionText} ({AppPaths.Flavor}, packaged: {PackageInfo.IsPackaged}), winget {Settings.WingetVersion}, admin: {SystemActions.IsAdministrator}");
        }

        await CheckForUpdatesCoreAsync();
    }

    /// <summary>
    /// Asks winget (and GitHub for Setupwise itself) for updates – the background check of R-24. Does nothing while
    /// a run is going on; reads winget's state first if that has not happened yet.
    /// </summary>
    public async Task CheckForUpdatesAsync()
    {
        if (_initialization is null)
        {
            await InitializeAsync();
            return;
        }
        if (!_initialization.IsCompleted || _packages is null || IsRunning || IsConsoleRunning || IsBusyIndicatorVisible) return;
        await CheckForUpdatesCoreAsync();
    }

    private async Task CheckForUpdatesCoreAsync()
    {
        var appUpdate = CheckForAppUpdateAsync();
        var refreshed = await RefreshInstalledCoreAsync();
        await appUpdate;
        ReportUpdates(refreshed);
    }

    private async Task RefreshInstalledAsync()
    {
        if (await RefreshInstalledCoreAsync()) ReportUpdates(appsRefreshed: true);
    }

    /// <summary>
    /// After a look for updates: one notification for updates the user does not know yet, if they turned that on and
    /// the window is not on screen (R-24). What is on screen counts as known, so nothing is ever reported twice.
    /// </summary>
    private void ReportUpdates(bool appsRefreshed)
    {
        var pending = appsRefreshed && _store.InstalledStateKnown ? _store.Updates.Select(u => u.Id).ToList() : null;
        var release = _appRelease;
        var notifier = Notifier;
        var userSees = notifier is null || notifier.IsWindowVisible;
        var notify = !userSees && _settings.Background.NotifyUpdates;

        if (notify)
        {
            var names = new List<string>();
            if (release is not null && release.Version.ToString() != _settings.KnownAppVersion) names.Add($"Setupwise {release.Version}");
            if (pending is not null)
                names.AddRange(UpdateNotifications.Unseen(pending, _settings.KnownUpdates).Select(id => _store.Find(id)?.Name ?? id));
            if (names.Count > 0)
            {
                var (shown, more) = UpdateNotifications.Shorten(names);
                var list = string.Join(", ", shown);
                AppLog.Write($"Notification: {names.Count} new update(s)");
                notifier!.Show(new AppNotification(
                    names.Count == 1 ? Loc.T("Notify_Update_Title") : Loc.F("Notify_Updates_Title", names.Count),
                    more > 0 ? Loc.F("Notify_Updates_More", list, more) : list,
                    ShowUpdates));
            }
        }

        if (userSees || notify)
        {
            if (pending is not null) _settings.KnownUpdates = UpdateNotifications.Remember(pending);
            if (release is not null) _settings.KnownAppVersion = release.Version.ToString();
        }
        if (pending is not null) _settings.LastUpdateCheck = DateTimeOffset.Now;
        _settings.Save();
    }

    /// <returns>False if winget could not be asked.</returns>
    private async Task<bool> RefreshInstalledCoreAsync()
    {
        if (_packages is null) return false;
        Updates.SetChecking(true);
        Installed.SetChecking(true);
        IsBusyIndicatorVisible = true;
        if (!IsRunning) StatusText = Loc.T("Bar_LoadingInstalled");
        try
        {
            var installed = await _packages.GetInstalledAsync();
            var upgrades = await _packages.GetUpgradesAsync(_settings.Install);
            var pinned = await GetPinnedAsync();
            var shown = SkippedUpdates.Remove(upgrades, _settings.SkippedUpdates);
            _store.ApplyInstalled(installed, shown, pinned);
            _updatesNav.BadgeCount = _store.Updates.Count;
            _hiddenUpdates.Clear();
            _hiddenUpdates.UnionWith(upgrades.Where(u => SkippedUpdates.IsSkipped(u, _settings.SkippedUpdates)).Select(u => u.Id));
            UpdateIgnored();
            Home.RefreshUpdates();
            AppLog.Write($"{installed.Count} installed apps, {upgrades.Count} updates available ({upgrades.Count - shown.Count} skipped), {pinned.Count} excluded from updates");
            _icons.Request(_store.Updates);
            OnSelectionChanged();
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Write($"Reading installed apps failed: {ex}");
            ShowInfo(InfoMessage.Warning(Loc.T("Error_Title"), Loc.F("Winget_Failed", ex.Message)));
            return false;
        }
        finally
        {
            Updates.SetChecking(false);
            Installed.SetChecking(false);
            IsBusyIndicatorVisible = false;
            if (!IsRunning) StatusText = Loc.T("Bar_Ready");
        }
    }

    private async Task<IReadOnlyList<string>> GetPinnedAsync()
    {
        if (_packages is null) return [];
        try
        {
            return await _packages.GetPinnedAsync();
        }
        catch (Exception ex)
        {
            // Older winget versions have no "pin"; that must not break the update list.
            AppLog.Write($"Reading pins failed: {ex.Message}");
            return [];
        }
    }

    private async Task CheckForAppUpdateAsync()
    {
        // The Store build is updated by the Store; its own check stays off (R-13).
        if (!AppPaths.Features.CheckForAppUpdates || !_settings.CheckForAppUpdates) return;
        var release = await new AppUpdateChecker(_http, AppPaths.GitHubRepository).FindNewerAsync(AppPaths.AppVersion, _settings.IncludePreReleases);
        _appRelease = release;
        if (release is null || Info is not null) return;
        var title = Loc.T(release.Version.IsPreRelease ? "AppUpdate_BetaTitle" : "AppUpdate_Title");
        ShowInfo(new InfoMessage(InfoKind.Info, title, Loc.F("AppUpdate_Text", release.Version),
            Loc.T("AppUpdate_Download"), () => SystemActions.Open(release.PageUrl)));
    }

    /// <summary>Newer Setupwise found by the last check, for the update notification.</summary>
    private AppRelease? _appRelease;

    // ---------- Exclude from updates ----------

    public async Task SetPinnedAsync(PackageItem item, bool pinned)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_packages is null || !CanRun) return;

        IsBusyIndicatorVisible = true;
        AppLog.Write($"{(pinned ? "Excluding" : "Including")} {item.Name} ({item.Id}) {(pinned ? "from" : "in")} updates");
        try
        {
            var result = await _packages.SetPinnedAsync(item.Id, pinned, line => AppLog.Write("    " + line));
            if (!result.IsSuccess)
            {
                ShowInfo(InfoMessage.Warning(Loc.T("Error_Title"), Loc.F("Pin_Failed", item.Name, WingetExitCodes.ToHex(result.ExitCode))));
                return;
            }

            item.IsPinned = pinned;
            UpdateIgnored();
            if (pinned)
            {
                if (item.HasUpdate) item.IsSelected = false;
                _store.HideUpdate(item);
                _updatesNav.BadgeCount = _store.Updates.Count;
                ShowInfo(InfoMessage.Success(Loc.T("Pin_DoneTitle"), Loc.F("Pin_Done", item.Name)));
            }
            else
            {
                ShowInfo(InfoMessage.Success(Loc.T("Pin_RemovedTitle"), Loc.F("Pin_Removed", item.Name)));
                await RefreshInstalledAsync(); // an update that was hidden by the pin shows up again
            }
        }
        finally
        {
            IsBusyIndicatorVisible = false;
            OnSelectionChanged();
        }
    }

    /// <summary>"Skip version X": hides exactly this update; a newer version shows up again.</summary>
    public void SkipUpdate(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!item.HasUpdate || item.AvailableVersion is not { } version) return;
        Ignore(item, version);
        ShowInfo(InfoMessage.Info(Loc.T("Skip_DoneTitle"), Loc.F("Skip_Done", item.Name, version)));
    }

    /// <summary>"Ignore package" (like UniGetUI): no updates of this package are shown until the user undoes it.</summary>
    public void IgnorePackage(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Ignore(item, SkippedUpdates.AllVersions);
        ShowInfo(InfoMessage.Info(Loc.T("Ignore_DoneTitle"), Loc.F("Ignore_Done", item.Name)));
    }

    private void Ignore(PackageItem item, string version)
    {
        _settings.SkippedUpdates[item.Id] = version;
        _settings.Save();
        AppLog.Write(version == SkippedUpdates.AllVersions
            ? $"Ignoring all updates of {item.Name} ({item.Id})"
            : $"Skipping version {version} of {item.Name} ({item.Id})");
        if (item.HasUpdate)
        {
            item.IsSelected = false;
            _store.HideUpdate(item);
            _hiddenUpdates.Add(item.Id);
        }
        _updatesNav.BadgeCount = _store.Updates.Count;
        UpdateIgnored();
        OnSelectionChanged();
        Settings.RefreshSkippedUpdates();
    }

    /// <summary>Stops ignoring all packages and skipping versions (not the winget pins).</summary>
    public async Task ResetSkippedUpdatesAsync()
    {
        _settings.SkippedUpdates.Clear();
        _settings.Save();
        _hiddenUpdates.Clear();
        UpdateIgnored();
        Settings.RefreshSkippedUpdates();
        if (SelectedNav == _skippedNav && !_skippedNav.IsVisible) SelectedNav = _updatesNav;
        await RefreshInstalledAsync();
    }

    /// <summary>Stops ignoring this package / skipping its version (context menu).</summary>
    public async Task UnskipUpdateAsync(PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _settings.SkippedUpdates.Remove(item.Id);
        _settings.Save();
        _hiddenUpdates.Remove(item.Id);
        UpdateIgnored();
        Settings.RefreshSkippedUpdates();
        if (SelectedNav == _skippedNav && !_skippedNav.IsVisible) SelectedNav = _updatesNav;
        await RefreshInstalledAsync();
    }

    public bool IsUpdateSkipped(PackageItem item) => item?.SkippedVersion is not null;

    /// <summary>Ids whose available update is hidden right now by a skipped version (known after asking winget).</summary>
    private readonly HashSet<string> _hiddenUpdates = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Fills "Ignored packages": ignored packages, skipped versions that still hide an update, and packages
    /// excluded from updates with a winget pin. The navigation entry only shows while there are some.
    /// </summary>
    private void UpdateIgnored()
    {
        var entries = _settings.SkippedUpdates
            .Where(s => s.Value == SkippedUpdates.AllVersions || !_store.InstalledStateKnown || _hiddenUpdates.Contains(s.Key))
            .ToDictionary(s => s.Key, s => s.Value, StringComparer.OrdinalIgnoreCase);
        foreach (var item in _store.All) item.SkippedVersion = entries.GetValueOrDefault(item.Id);
        var items = entries.Keys.Select(id => _store.GetOrCreate(id, id))
            .Concat(_store.All.Where(i => i.IsPinned))
            .Distinct()
            .ToList();
        Skipped.Show(items);
        _skippedNav.BadgeCount = items.Count;
        _skippedNav.IsVisible = items.Count > 0;
    }

    // ---------- Console (own winget commands) ----------

    [ObservableProperty]
    public partial bool IsConsoleOpen { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunConsoleCommand))]
    public partial string ConsoleInput { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand), nameof(RunConsoleCommand), nameof(StopConsoleCommand))]
    public partial bool IsConsoleRunning { get; set; }

    [RelayCommand]
    private void ToggleConsole()
    {
        IsConsoleOpen = !IsConsoleOpen;
        if (IsConsoleOpen) IsLogOpen = true;
    }

    private bool CanRunConsole => CanRun && ConsoleCommand.Parse(ConsoleInput).Count > 0;

    [RelayCommand(CanExecute = nameof(CanRunConsole))]
    private async Task RunConsoleAsync()
    {
        var args = ConsoleCommand.Parse(ConsoleInput);
        if (args.Count == 0) return;
        ConsoleInput = string.Empty;
        await RunConsoleArgumentsAsync(args);
    }

    private async Task RunConsoleArgumentsAsync(IReadOnlyList<string> args)
    {
        if (_packages is null) return;
        using var cancellation = new CancellationTokenSource();
        _consoleCancellation = cancellation;
        IsConsoleRunning = true;
        IsLogOpen = true;
        AppLog.Write("> winget " + string.Join(' ', args.Select(a => a.Contains(' ', StringComparison.Ordinal) || a.Length == 0 ? $"\"{a}\"" : a)));
        try
        {
            var exitCode = await _packages.RunCommandAsync(args, AppLog.Write, cancellation.Token);
            AppLog.Write(Loc.F("Console_Finished", WingetExitCodes.ToHex(exitCode)));
        }
        catch (OperationCanceledException)
        {
            AppLog.Write(Loc.T("Console_Stopped"));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            AppLog.Write(Loc.F("Winget_Failed", ex.Message));
        }
        finally
        {
            _consoleCancellation = null;
            IsConsoleRunning = false;
        }

        // The command may have changed what is installed.
        if (args[0].ToLowerInvariant() is "install" or "add" or "upgrade" or "update" or "uninstall" or "remove" or "rm" or "pin" or "import")
            await RefreshInstalledAsync();
    }

    private bool CanStopConsole => IsConsoleRunning;

    [RelayCommand(CanExecute = nameof(CanStopConsole))]
    private void StopConsole() => _consoleCancellation?.Cancel();

    // ---------- Info bar ----------

    [ObservableProperty]
    public partial InfoMessage? Info { get; set; }

    public void ShowInfo(InfoMessage message) => Info = message;

    [RelayCommand]
    private void CloseInfo() => Info = null;

    [RelayCommand]
    private void RunInfoAction() => Info?.Action?.Invoke();

    // ---------- Log panel ----------

    public ObservableCollection<string> LogLines { get; } = [];

    [ObservableProperty]
    public partial bool IsLogOpen { get; set; }

    partial void OnIsLogOpenChanged(bool value)
    {
        if (value) IsLogMinimized = false;
    }

    /// <summary>The log was folded into the slim bar at the bottom by switching pages.</summary>
    [ObservableProperty]
    public partial bool IsLogMinimized { get; set; }

    /// <summary>Newest log line, shown in the folded log bar.</summary>
    [ObservableProperty]
    public partial string? LastLogLine { get; set; }

    [RelayCommand]
    private void ToggleLog()
    {
        IsLogOpen = !IsLogOpen;
        IsLogMinimized = false;
    }

    [RelayCommand]
    private void RestoreLog() => IsLogOpen = true;

    [RelayCommand]
    private void DismissLogBar() => IsLogMinimized = false;

    [RelayCommand]
    private void ClearLog() => LogLines.Clear();

    [RelayCommand]
    private static void OpenLogFolder()
    {
        System.IO.Directory.CreateDirectory(AppPaths.Logs);
        SystemActions.Open(AppPaths.Logs);
    }

    private void OnLogLine(string line)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        dispatcher.BeginInvoke(() =>
        {
            LogLines.Add(line);
            if (!string.IsNullOrWhiteSpace(line)) LastLogLine = line.Trim();
            while (LogLines.Count > MaxLogLines) LogLines.RemoveAt(0);
        });
    }
}
