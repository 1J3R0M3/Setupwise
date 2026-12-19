namespace Setupwise.Core.Distribution;

/// <summary>A feature card of the animated intro on the first start (R-23).</summary>
public enum IntroFeature
{
    /// <summary>Pick apps from the catalog, profiles or the search.</summary>
    PickApps,

    /// <summary>Install everything in one go with winget.</summary>
    InstallAll,

    /// <summary>Updates of installed apps; Setupwise also looks for its own new versions.</summary>
    Updates,

    /// <summary>Updates of installed apps; the Microsoft Store updates Setupwise itself.</summary>
    UpdatesStore,

    /// <summary>Windows tweaks with one click (installer/zip build only; the Store only links to Windows Settings).</summary>
    Tweaks,
}

public static class IntroFeatures
{
    /// <summary>The feature cards the intro shows for a build, in order.</summary>
    public static IReadOnlyList<IntroFeature> For(AppFeatures features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var list = new List<IntroFeature>
        {
            IntroFeature.PickApps,
            IntroFeature.InstallAll,
            features.CheckForAppUpdates ? IntroFeature.Updates : IntroFeature.UpdatesStore,
        };
        if (features.TweaksApply) list.Add(IntroFeature.Tweaks);
        return list;
    }
}
