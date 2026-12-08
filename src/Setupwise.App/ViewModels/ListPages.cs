using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.App.Models;
using Setupwise.App.Services;
using Setupwise.Core.Catalog;
using Setupwise.Core.Packages;
using Wpf.Ui.Controls;

namespace Setupwise.App.ViewModels;

public sealed class CategoryViewModel : PackageListPageViewModel
{
    private readonly CatalogCategory _category;

    public CategoryViewModel(CatalogCategory category, PackageStore store, IEnumerable<PackageItem> items)
        : base(store, new ObservableCollection<PackageItem>(items))
    {
        _category = category;
        Symbol = Enum.TryParse<SymbolRegular>(category.Icon, out var symbol) ? symbol : SymbolRegular.Apps24;
    }

    public override string Title => _category.Name.Get(Loc.Instance.Culture);
    public override SymbolRegular Symbol { get; }
    public override string EmptyText => Loc.T("Category_Empty");
}

public sealed class SelectionViewModel : PackageListPageViewModel
{
    private readonly PackageStore _store;

    public SelectionViewModel(PackageStore store, UserCategoriesService categories) : base(store, store.Selected)
    {
        _store = store;
        ClearCommand = new RelayCommand(_store.ClearSelection);
        SaveAsCategoryCommand = new RelayCommand(() => categories.CreateInteractively(_store.Selected.ToList()));
        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(ShowSaveAsCategory));
    }

    public override string Title => Loc.T("Nav_Selection");
    public override SymbolRegular Symbol => SymbolRegular.TaskListSquareLtr24;
    public override string? Subtitle => Loc.T("Selection_Subtitle");
    public override string EmptyText => Loc.T("Selection_Empty");
    public bool ShowSaveAsCategory => HasItems;

    public IRelayCommand ClearCommand { get; }
    public IRelayCommand SaveAsCategoryCommand { get; }
}

public sealed partial class UpdatesViewModel : PackageListPageViewModel
{
    private readonly PackageStore _store;
    private readonly Func<Task> _refresh;

    public UpdatesViewModel(PackageStore store, Func<Task> refresh) : base(store, store.Updates)
    {
        _store = store;
        _refresh = refresh;
    }

    public override string Title => Loc.T("Nav_Updates");
    public override SymbolRegular Symbol => SymbolRegular.ArrowSync24;
    public override string? Subtitle => Loc.T("Updates_Subtitle");

    public override string EmptyText => _store.InstalledStateKnown ? Loc.T("Updates_None") : Loc.T("Updates_NotChecked");

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RefreshAsync()
    {
        await _refresh();
        RaiseEmptyTextChanged();
    }

    public void SetChecking(bool checking)
    {
        IsBusy = checking;
        BusyText = checking ? Loc.T("Updates_Checking") : null;
        RaiseEmptyTextChanged();
    }
}

/// <summary>
/// "Ignored packages" (like UniGetUI): packages whose updates are ignored, skipped versions and packages excluded from
/// updates with a winget pin. The entry in the navigation only shows while there are some.
/// </summary>
public sealed partial class IgnoredPackagesViewModel : PackageListPageViewModel
{
    private readonly Func<Task> _showAllAgain;

    public IgnoredPackagesViewModel(PackageStore store, Func<Task> showAllAgain) : base(store, [])
    {
        _showAllAgain = showAllAgain;
    }

    public override string Title => Loc.T("Nav_Ignored");
    public override SymbolRegular Symbol => SymbolRegular.EyeOff24;
    public override string? Subtitle => Loc.T("Ignored_Subtitle");
    public override string EmptyText => Loc.T("Ignored_Empty");

    /// <summary>Shows the ignored packages.</summary>
    public void Show(IEnumerable<PackageItem> items)
    {
        Items.Clear();
        foreach (var item in items.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase)) Items.Add(item);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ShowAllAgainAsync() => _showAllAgain();
}

/// <summary>
/// Installed apps (R-06), managed like in UniGetUI (R-21): filter, uninstall the selected apps; reinstall, repair and
/// uninstall single apps from the context menu.
/// </summary>
public sealed partial class InstalledViewModel : PackageListPageViewModel
{
    private readonly PackageStore _store;
    private readonly Func<Task> _refresh;
    private readonly Func<IReadOnlyList<PackageItem>, Task> _uninstall;

    /// <param name="uninstall">Asks and uninstalls the given apps.</param>
    public InstalledViewModel(PackageStore store, Func<Task> refresh, Func<IReadOnlyList<PackageItem>, Task> uninstall) : base(store, [])
    {
        _store = store;
        _refresh = refresh;
        _uninstall = uninstall;
        store.Installed.CollectionChanged += OnInstalledChanged;
        store.SelectionChanged += (_, _) => UninstallSelectedCommand.NotifyCanExecuteChanged();
        Rebuild();
    }

    public override string Title => Loc.T("Nav_Installed");
    public override SymbolRegular Symbol => SymbolRegular.AppsList24;
    public override string? Subtitle => Loc.T("Installed_Subtitle");

    public override string EmptyText => !_store.InstalledStateKnown ? Loc.T("Updates_NotChecked")
        : _store.Installed.Count > 0 ? Loc.F("Installed_NoMatch", Filter.Trim())
        : Loc.T("Installed_None");

    /// <summary>Shows only apps whose name or id contains this text.</summary>
    [ObservableProperty]
    public partial string Filter { get; set; } = string.Empty;

    partial void OnFilterChanged(string value)
    {
        Rebuild();
        RaiseEmptyTextChanged();
    }

    private bool Matches(PackageItem item)
    {
        var filter = Filter.Trim();
        return filter.Length == 0
            || item.Name.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || item.Id.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }

    private void Rebuild()
    {
        Items.Clear();
        foreach (var item in _store.Installed.Where(Matches)) Items.Add(item);
    }

    // The store resets and changes the list one item at a time; keep the filtered view in step without rebuilding it
    // for every single change (that would re-create every card each time).
    private void OnInstalledChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewItems is { Count: 1 } && e.NewItems[0] is PackageItem added:
                if (!Matches(added)) break;
                var index = _store.Installed.Take(e.NewStartingIndex).Count(Matches);
                Items.Insert(Math.Min(index, Items.Count), added);
                break;
            case NotifyCollectionChangedAction.Remove when e.OldItems is { Count: 1 } && e.OldItems[0] is PackageItem removed:
                Items.Remove(removed);
                break;
            case NotifyCollectionChangedAction.Reset:
                Items.Clear();
                break;
            default:
                Rebuild();
                break;
        }
    }

    private List<PackageItem> SelectedInstalled => _store.Selected.Where(i => i.IsInstalled).ToList();

    private bool CanUninstallSelected => _store.Selected.Any(i => i.IsInstalled);

    [RelayCommand(CanExecute = nameof(CanUninstallSelected), AllowConcurrentExecutions = false)]
    private Task UninstallSelectedAsync() => _uninstall(SelectedInstalled);

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RefreshAsync()
    {
        await _refresh();
        RaiseEmptyTextChanged();
    }

    public void SetChecking(bool checking)
    {
        IsBusy = checking;
        BusyText = checking ? Loc.T("Updates_Checking") : null;
        RaiseEmptyTextChanged();
    }
}

public sealed partial class SearchViewModel : PackageListPageViewModel
{
    private readonly IPackageManager? _packages;
    private readonly PackageStore _store;
    private readonly IconLoader _icons;
    private string _emptyText = Loc.T("Search_Empty");

    public SearchViewModel(IPackageManager? packages, PackageStore store, IconLoader icons)
        : base(store, [])
    {
        _packages = packages;
        _store = store;
        _icons = icons;
    }

    public override string Title => Loc.T("Nav_Search");
    public override SymbolRegular Symbol => SymbolRegular.Search24;
    public override string? Subtitle => Loc.T("Search_Subtitle");
    public override string EmptyText => _emptyText;

    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task SearchAsync()
    {
        var query = Query.Trim();
        if (query.Length == 0 || _packages is null) return;

        IsBusy = true;
        BusyText = Loc.F("Search_Running", query);
        try
        {
            var results = await _packages.SearchAsync(query);

            // Keep checked results of the previous search, so nothing selected gets lost.
            var keep = Items.Where(i => i.IsSelected).ToList();
            Items.Clear();
            foreach (var item in keep) Items.Add(item);
            foreach (var result in results)
            {
                var item = _store.GetOrCreate(result.Id, result.Name);
                item.Version ??= result.Version;
                if (!Items.Contains(item)) Items.Add(item);
            }

            _emptyText = Loc.F("Search_NoResults", query);
            AppLog.Write($"Search \"{query}\": {results.Count} results");
            _icons.Request(Items);
        }
        catch (Exception ex)
        {
            _emptyText = Loc.F("Winget_Failed", ex.Message);
            AppLog.Write($"Search failed: {ex}");
        }
        finally
        {
            IsBusy = false;
            BusyText = null;
            RaiseEmptyTextChanged();
        }
    }
}
