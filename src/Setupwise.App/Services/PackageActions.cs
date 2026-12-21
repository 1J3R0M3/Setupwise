using Setupwise.App.Models;
using Setupwise.Core.Packages;

namespace Setupwise.App.Services;

/// <summary>What the context menu of an app card can do with the app (implemented by the main view model).</summary>
public interface IPackageActions
{
    /// <summary>False while the queue or a console command runs, or without winget.</summary>
    bool CanRun { get; }

    /// <summary>The winget options from the settings; the app's own choice is applied on top.</summary>
    InstallOptions DefaultOptions { get; }

    /// <summary>Installs or updates just this app right away, with the settings and the app's own choice.</summary>
    Task RunNowAsync(PackageItem item);

    /// <summary>
    /// Installs or updates the app right away with one extra option for this run only ("Install with options"), or
    /// after a failure runs what failed again with it ("Try again").
    /// </summary>
    Task RetryAsync(PackageItem item, RetryVariant variant);

    /// <summary>Asks once, then uninstalls the apps one after another.</summary>
    Task UninstallAsync(IReadOnlyList<PackageItem> items);

    /// <summary>
    /// Runs the installer of an installed app again (<c>install --force</c>), or with <paramref name="clean"/>
    /// uninstalls it first and then installs it again.
    /// </summary>
    Task ReinstallAsync(PackageItem item, bool clean);

    /// <summary>Lets the app's installer repair it (<c>winget repair</c>).</summary>
    Task RepairAsync(PackageItem item);

    /// <summary>Shows what winget knows about the app (<c>winget show</c>) in the console.</summary>
    Task ShowDetailsAsync(PackageItem item);

    /// <summary>False in the Store build: it cannot elevate, so "unlock in winget" is not offered there.</summary>
    bool CanUnlockHashOverride { get; }

    /// <summary>Remembers "Install for" / installation mode for this app (empty choice = back to the settings).</summary>
    void SetChoice(PackageItem item, AppInstallChoice choice);

    /// <summary>Excludes the app from updates (winget pin) or allows updates again.</summary>
    Task SetPinnedAsync(PackageItem item, bool pinned);

    /// <summary>Hides the currently available update until a newer version appears.</summary>
    void SkipUpdate(PackageItem item);

    /// <summary>Ignores every update of this package (like UniGetUI), until the user undoes it.</summary>
    void IgnorePackage(PackageItem item);

    /// <summary>True while the package is ignored or one of its versions is skipped.</summary>
    bool IsUpdateSkipped(PackageItem item);

    /// <summary>Stops ignoring the package / skipping its version.</summary>
    Task UnskipUpdateAsync(PackageItem item);
}

public static class PackageActions
{
    /// <summary>Used by the package context menu, which lives outside the view model tree.</summary>
    public static IPackageActions? Current { get; set; }
}
