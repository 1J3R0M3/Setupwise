namespace Setupwise.Core.Background;

/// <summary>How often Setupwise looks for app updates while it runs in the background (R-24).</summary>
public enum UpdateCheckInterval
{
    EveryFourHours,
    Daily,
    Weekly,
}

/// <summary>
/// Running in the background and notifications (R-24). Everything is off until the user turns it on: Setupwise never
/// decides on its own to stay in the notification area or to show a notification.
/// </summary>
public sealed record BackgroundOptions
{
    /// <summary>Closing the window keeps Setupwise running in the notification area.</summary>
    public bool RunInBackground { get; init; }

    /// <summary>Start Setupwise hidden in the notification area when the user signs in (installer/zip build only).</summary>
    public bool StartWithWindows { get; init; }

    /// <summary>Look for app updates now and then and show one notification for updates that are new.</summary>
    public bool NotifyUpdates { get; init; }

    public UpdateCheckInterval UpdateInterval { get; init; } = UpdateCheckInterval.Daily;

    /// <summary>Show a notification when installs or updates finish while the window is not in front.</summary>
    public bool NotifyRunFinished { get; init; }

    /// <summary>Everything off: the state before the user chose anything.</summary>
    public static BackgroundOptions Off { get; } = new();

    /// <summary>Starting with Windows only makes sense when Setupwise may stay in the background, and only where the build supports it.</summary>
    public bool WantsAutostart(bool supported) => supported && RunInBackground && StartWithWindows;
}

/// <summary>When the next background look for updates is due.</summary>
public static class BackgroundSchedule
{
    public static TimeSpan Length(UpdateCheckInterval interval) => interval switch
    {
        UpdateCheckInterval.EveryFourHours => TimeSpan.FromHours(4),
        UpdateCheckInterval.Weekly => TimeSpan.FromDays(7),
        _ => TimeSpan.FromDays(1),
    };

    /// <param name="lastCheck">When winget was last asked for updates (also by the user), or null if never.</param>
    public static bool IsDue(DateTimeOffset? lastCheck, UpdateCheckInterval interval, DateTimeOffset now)
    {
        if (lastCheck is not { } last) return true;
        if (last > now) return true; // the clock was set back: do not wait for a time far in the future
        return now - last >= Length(interval);
    }
}
