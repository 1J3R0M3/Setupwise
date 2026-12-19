namespace Setupwise.Core.Distribution;

/// <summary>How this build of Setupwise is distributed. Set at build time with <c>-p:SetupwiseFlavor=Store</c>.</summary>
public enum BuildFlavor
{
    /// <summary>Installer and portable zip from GitHub Releases.</summary>
    Standard,

    /// <summary>MSIX package from the Microsoft Store: the Store installs and updates it.</summary>
    Store,
}

/// <summary>Features that depend on how Setupwise is distributed.</summary>
/// <param name="CheckForAppUpdates">Ask GitHub Releases for a newer Setupwise. Off in the Store: the Store updates the app.</param>
/// <param name="AutoUpdate">Download and install Setupwise updates itself (R-14). Off in the Store for the same reason.</param>
/// <param name="SelfElevation">
/// Start Setupwise or helper commands with "Run as administrator". Off in the Store: an MSIX package needs the
/// restricted capability <c>allowElevation</c> for that, and the Store only grants it under strict criteria.
/// </param>
/// <param name="TweaksPage">
/// The page *Windows tweaks* with the state of every tweak (R-19). On in both builds; in the Store it only shows the
/// state and opens the matching Windows Settings page (R-25).
/// </param>
/// <param name="TweaksApply">
/// Apply and undo tweaks, with a restore point (R-19). Off in the Store: the tweaks write the registry, partly as
/// administrator; registry writes of an MSIX package are virtualized and the Store build does not elevate.
/// </param>
/// <param name="Autostart">
/// Start with Windows (R-24) through the "Run" value in HKEY_CURRENT_USER. Off in the Store: registry writes of an MSIX
/// package are virtualized, so Windows would never see the value; a packaged app needs a startup task in its manifest.
/// </param>
public sealed record AppFeatures(bool CheckForAppUpdates, bool AutoUpdate, bool SelfElevation, bool TweaksPage, bool TweaksApply, bool Autostart)
{
    public static AppFeatures For(BuildFlavor flavor) => flavor switch
    {
        BuildFlavor.Store => new AppFeatures(CheckForAppUpdates: false, AutoUpdate: false, SelfElevation: false, TweaksPage: true, TweaksApply: true /* TEST BRANCH feature/r25-store-hkcu-test: HKCU tweaks only, never merge */, Autostart: false),
        _ => new AppFeatures(CheckForAppUpdates: true, AutoUpdate: true, SelfElevation: true, TweaksPage: true, TweaksApply: true, Autostart: true),
    };
}

public static class BuildFlavors
{
    /// <summary>Name of the assembly metadata entry that carries the flavour (see Setupwise.App.csproj).</summary>
    public const string MetadataKey = "SetupwiseFlavor";

    /// <summary>Reads the flavour from the build property; empty or unknown values mean <see cref="BuildFlavor.Standard"/>.</summary>
    public static BuildFlavor Parse(string? value) =>
        string.Equals(value?.Trim(), nameof(BuildFlavor.Store), StringComparison.OrdinalIgnoreCase)
            ? BuildFlavor.Store
            : BuildFlavor.Standard;
}
