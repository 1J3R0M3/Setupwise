using System.Windows;
using System.Windows.Controls;
using Setupwise.App.Localization;
using Setupwise.App.Models;
using Setupwise.Core.Packages;
using Wpf.Ui.Controls;
using MenuItem = System.Windows.Controls.MenuItem;

namespace Setupwise.App.Services;

/// <summary>
/// Right-click menu of a package card: install or update the app right away, with one-off options (installer
/// wizard, scope, no hash check, force, no dependencies) or retry it with them after it failed, reinstall, repair
/// or uninstall an installed app, remember "Install for" / installation mode for this app, ignore it or skip a version, show its details, add it to one of the user's categories
/// (checked = already in there, click again to remove) or create a new category with it.
/// Attached in XAML with <c>services:PackageContextMenu.IsEnabled="True"</c>.
/// </summary>
public static class PackageContextMenu
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(PackageContextMenu), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not true) return;
        // An (empty) menu must exist up front, otherwise WPF does not open it on the first right-click.
        element.ContextMenu = new ContextMenu();
        element.ContextMenuOpening += OnOpening;
    }

    private static void OnOpening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: PackageItem item, ContextMenu: { } menu } || !Fill(menu, item))
            e.Handled = true;
    }

    /// <summary>Fills <paramref name="menu"/> for <paramref name="item"/>; false if the app is not ready for it yet.</summary>
    public static bool Fill(ContextMenu menu, PackageItem item)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(item);
        if (UserCategoriesService.Current is not { } service) return false;

        menu.Items.Clear();

        if (PackageActions.Current is { } actions)
        {
            AddRunItems(menu, item, actions);
            menu.Items.Add(new Separator());
        }

        var addTo = new MenuItem { Header = Loc.T("Menu_AddToCategory"), Icon = new SymbolIcon(SymbolRegular.FolderAdd24) };
        foreach (var category in service.Categories)
        {
            var entry = new MenuItem { Header = category.Title, IsCheckable = true, IsChecked = category.Contains(item) };
            var target = category;
            entry.Click += (_, _) => service.Toggle(target, item);
            addTo.Items.Add(entry);
        }
        if (service.Categories.Count > 0) addTo.Items.Add(new Separator());

        var create = new MenuItem { Header = Loc.T("Menu_NewCategory"), Icon = new SymbolIcon(SymbolRegular.Add24) };
        create.Click += (_, _) => service.CreateInteractively([item]);
        addTo.Items.Add(create);

        menu.Items.Add(addTo);
        menu.Items.Add(new Separator());

        if (PackageActions.Current is { } details)
        {
            var show = new MenuItem { Header = Loc.T("Menu_Details"), Icon = new SymbolIcon(SymbolRegular.Info24), IsEnabled = details.CanRun };
            show.Click += async (_, _) => await details.ShowDetailsAsync(item);
            menu.Items.Add(show);
        }
        var copy = new MenuItem { Header = Loc.T("Menu_CopyId"), Icon = new SymbolIcon(SymbolRegular.Copy24) };
        copy.Click += (_, _) => CopyToClipboard(item.Id);
        menu.Items.Add(copy);

        var select = new MenuItem { Header = Loc.T(item.IsSelected ? "Menu_Unselect" : "Menu_Select") };
        select.Click += (_, _) => item.IsSelected = !item.IsSelected;
        menu.Items.Add(select);
        return true;
    }

    private static void CopyToClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program holds the clipboard; nothing to do about it.
        }
    }

    private static void AddRunItems(ContextMenu menu, PackageItem item, IPackageActions actions)
    {
        var canRun = actions.CanRun;
        var update = item.HasUpdate;

        // "Install now" makes no sense for an app that is installed and up to date.
        if (update || !item.IsInstalled)
        {
            var now = new MenuItem
            {
                Header = Loc.T(update ? "Menu_UpdateNow" : "Menu_InstallNow"),
                Icon = new SymbolIcon(update ? SymbolRegular.ArrowSync24 : SymbolRegular.ArrowDownload24),
                IsEnabled = canRun,
            };
            now.Click += async (_, _) => await actions.RunNowAsync(item);
            menu.Items.Add(now);
        }

        // One-off options for this run only: they act right away, nothing is stored. A failed app gets the same
        // options under "Try again" instead.
        if ((update || !item.IsInstalled) && item.Status != PackageStatus.Failed)
        {
            var with = new MenuItem
            {
                Header = Loc.T(update ? "Menu_UpdateWith" : "Menu_InstallWith"),
                Icon = new SymbolIcon(SymbolRegular.Options24),
                IsEnabled = canRun,
            };
            AddOneOff(with, item, actions, "Menu_Option_Interactive", RetryVariant.Interactive);
            AddOneOff(with, item, actions, "Install_Scope_User", RetryVariant.UserScope);
            AddOneOff(with, item, actions, "Install_Scope_Machine", RetryVariant.MachineScope);
            with.Items.Add(new Separator());
            AddProblemOptions(with, item, actions, skipDependencies: true, ignoreHash: true);
            menu.Items.Add(with);
        }

        // Options that are only needed when something went wrong.
        if (item.Status == PackageStatus.Failed)
        {
            var uninstalling = item.LastKind == OperationKind.Uninstall;
            var retry = new MenuItem { Header = Loc.T("Menu_Retry"), Icon = new SymbolIcon(SymbolRegular.ArrowRepeatAll24), IsEnabled = canRun };
            AddOneOff(retry, item, actions, "Menu_Retry_Plain", RetryVariant.Plain);
            AddOneOff(retry, item, actions, uninstalling ? "Menu_Retry_InteractiveUninstall" : "Menu_Retry_Interactive", RetryVariant.Interactive);
            // Scope only matters for install and update; uninstall and repair leave it to winget.
            if (item.LastKind is not (OperationKind.Uninstall or OperationKind.Repair))
            {
                AddOneOff(retry, item, actions, "Install_Scope_User", RetryVariant.UserScope);
                AddOneOff(retry, item, actions, "Install_Scope_Machine", RetryVariant.MachineScope);
            }
            retry.Items.Add(new Separator());
            // winget uninstall knows neither --skip-dependencies nor --ignore-security-hash, repair has no --skip-dependencies.
            AddProblemOptions(retry, item, actions,
                skipDependencies: item.LastKind is not (OperationKind.Uninstall or OperationKind.Repair),
                ignoreHash: !uninstalling,
                forceKey: uninstalling ? "Menu_Retry_ForceUninstall" : "Menu_Retry_Force");
            menu.Items.Add(retry);
        }

        // Managing an installed app (R-21).
        if (item.IsInstalled)
        {
            var reinstall = new MenuItem { Header = Loc.T("Menu_Reinstall"), Icon = new SymbolIcon(SymbolRegular.ArrowCounterclockwise24), IsEnabled = canRun };
            reinstall.Click += async (_, _) => await actions.ReinstallAsync(item, clean: false);
            menu.Items.Add(reinstall);

            var clean = new MenuItem { Header = Loc.T("Menu_ReinstallClean"), Icon = new SymbolIcon(SymbolRegular.ArrowRepeatAll24), IsEnabled = canRun };
            clean.Click += async (_, _) => await actions.ReinstallAsync(item, clean: true);
            menu.Items.Add(clean);

            var repair = new MenuItem { Header = Loc.T("Menu_Repair"), Icon = new SymbolIcon(SymbolRegular.Wrench24), IsEnabled = canRun, ToolTip = Loc.T("Menu_Repair_Tooltip") };
            repair.Click += async (_, _) => await actions.RepairAsync(item);
            menu.Items.Add(repair);

            var uninstall = new MenuItem { Header = Loc.T("Menu_UninstallDots"), Icon = new SymbolIcon(SymbolRegular.Delete24), IsEnabled = canRun };
            uninstall.Click += async (_, _) => await actions.UninstallAsync([item]);
            menu.Items.Add(uninstall);
        }

        // Kept for this app: every later install or update uses it, also "Install" for the whole selection.
        var choice = item.Choice ?? new AppInstallChoice();
        var defaults = actions.DefaultOptions;
        menu.Items.Add(new Separator());
        var remember = new MenuItem { Header = Loc.T("Menu_Remember"), Icon = new SymbolIcon(SymbolRegular.Bookmark24), ToolTip = Loc.T("Menu_Remember_Tooltip") };
        AddCaption(remember, "Menu_Scope");
        AddChoice(remember, item, actions, Loc.F("Menu_FromSettings", ScopeName(defaults.Scope)), choice.Scope is null, choice with { Scope = null });
        AddChoice(remember, item, actions, Loc.T("Install_Scope_User"), choice.Scope == InstallScope.User, choice with { Scope = InstallScope.User });
        AddChoice(remember, item, actions, Loc.T("Install_Scope_Machine"), choice.Scope == InstallScope.Machine, choice with { Scope = InstallScope.Machine });
        remember.Items.Add(new Separator());
        AddCaption(remember, "Menu_Mode");
        AddChoice(remember, item, actions, Loc.F("Menu_FromSettings", ModeName(defaults.Mode)), choice.Mode is null, choice with { Mode = null });
        foreach (var value in new[] { InstallMode.Silent, InstallMode.Default, InstallMode.Interactive })
            AddChoice(remember, item, actions, ModeName(value), choice.Mode == value, choice with { Mode = value });
        menu.Items.Add(remember);

        if (item.IsInstalled || update) menu.Items.Add(new Separator());

        // "Ignore package" below replaced the winget pin ("Exclude from updates") – it did the same for the user.
        // Pins set earlier, or with winget itself, can still be lifted.
        if (item.IsPinned)
        {
            var unpin = new MenuItem { Header = Loc.T("Menu_Unpin"), Icon = new SymbolIcon(SymbolRegular.PinOff24), IsEnabled = canRun };
            unpin.Click += async (_, _) => await actions.SetPinnedAsync(item, false);
            menu.Items.Add(unpin);
        }

        if (update)
        {
            var skip = new MenuItem { Header = Loc.F("Menu_SkipVersion", item.AvailableVersion ?? string.Empty), Icon = new SymbolIcon(SymbolRegular.CalendarCancel24) };
            skip.Click += (_, _) => actions.SkipUpdate(item);
            menu.Items.Add(skip);
        }
        if (actions.IsUpdateSkipped(item))
        {
            var header = item.SkippedVersion == SkippedUpdates.AllVersions
                ? Loc.T("Menu_Unignore")
                : Loc.F("Menu_UnskipVersion", item.SkippedVersion ?? string.Empty);
            var unskip = new MenuItem { Header = header, Icon = new SymbolIcon(SymbolRegular.Eye24) };
            unskip.Click += async (_, _) => await actions.UnskipUpdateAsync(item);
            menu.Items.Add(unskip);
        }
        else if (update || item.IsInstalled)
        {
            var ignore = new MenuItem { Header = Loc.T("Menu_Ignore"), Icon = new SymbolIcon(SymbolRegular.EyeOff24) };
            ignore.Click += (_, _) => actions.IgnorePackage(item);
            menu.Items.Add(ignore);
        }
    }

    private static MenuItem AddOneOff(MenuItem parent, PackageItem item, IPackageActions actions, string key, RetryVariant variant)
    {
        var entry = new MenuItem { Header = Loc.T(key) };
        entry.Click += async (_, _) => await actions.RetryAsync(item, variant);
        parent.Items.Add(entry);
        return entry;
    }

    /// <summary>The winget options for when an installer refuses to run: force, no dependencies, no hash check.</summary>
    private static void AddProblemOptions(MenuItem parent, PackageItem item, IPackageActions actions, bool skipDependencies, bool ignoreHash, string forceKey = "Menu_Retry_Force")
    {
        // A hash mismatch is typical when the vendor replaced its installer before the catalog caught up.
        if (ignoreHash)
        {
            AddOneOff(parent, item, actions, "Menu_Retry_IgnoreHash", RetryVariant.IgnoreSecurityHash).ToolTip =
                Loc.T(actions.CanUnlockHashOverride ? "Menu_IgnoreHash_Tooltip" : "Menu_IgnoreHash_TooltipStore");
        }
        AddOneOff(parent, item, actions, forceKey, RetryVariant.Force);
        if (skipDependencies) AddOneOff(parent, item, actions, "Menu_Retry_SkipDependencies", RetryVariant.SkipDependencies);
    }

    /// <summary>A grey heading inside a submenu; it cannot be clicked.</summary>
    private static void AddCaption(MenuItem parent, string key) =>
        parent.Items.Add(new MenuItem { Header = Loc.T(key), IsEnabled = false });

    private static void AddChoice(MenuItem parent, PackageItem item, IPackageActions actions, string header, bool isChecked, AppInstallChoice choice)
    {
        var entry = new MenuItem { Header = header, IsCheckable = true, IsChecked = isChecked };
        entry.Click += (_, _) => actions.SetChoice(item, choice);
        parent.Items.Add(entry);
    }

    private static string ScopeName(InstallScope scope) => scope switch
    {
        InstallScope.User => Loc.T("Install_Scope_User"),
        InstallScope.Machine => Loc.T("Install_Scope_Machine"),
        _ => Loc.T("Option_Auto"),
    };

    private static string ModeName(InstallMode mode) => Loc.T(mode switch
    {
        InstallMode.Interactive => "Choice_Interactive",
        InstallMode.Default => "Choice_Progress",
        _ => "Choice_Silent",
    });
}
