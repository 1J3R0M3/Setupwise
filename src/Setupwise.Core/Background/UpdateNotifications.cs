namespace Setupwise.Core.Background;

/// <summary>
/// Keeps update notifications quiet (R-24): an app is reported once, not again on every check. It counts as known as
/// soon as the user saw it in the window or got a notification for it, and it stays known while its update is
/// pending, even when a newer version of the same update appears. Once the app is up to date, a later update is new again.
/// </summary>
public static class UpdateNotifications
{
    /// <summary>Package ids with an update the user does not know about yet, in the given order.</summary>
    /// <param name="pending">Ids of apps with an update that is shown (skipped and ignored ones left out).</param>
    /// <param name="known">Ids the user already saw or was told about.</param>
    public static IReadOnlyList<string> Unseen(IEnumerable<string> pending, IEnumerable<string> known)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(known);
        var knownSet = new HashSet<string>(known, StringComparer.OrdinalIgnoreCase);
        return pending.Where(knownSet.Add).ToList(); // Add also drops duplicates
    }

    /// <summary>
    /// What is known after a check: exactly the pending ids. Apps that were updated meanwhile drop out, so their next
    /// update is reported again.
    /// </summary>
    public static List<string> Remember(IEnumerable<string> pending)
    {
        ArgumentNullException.ThrowIfNull(pending);
        return pending.Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The first <paramref name="max"/> names for a short notification text, and how many are left out.</summary>
    public static (IReadOnlyList<string> Names, int More) Shorten(IReadOnlyList<string> names, int max = 3)
    {
        ArgumentNullException.ThrowIfNull(names);
        ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);
        // "A, B and 1 more" reads worse than "A, B, C": only shorten when at least two names would be left out.
        if (names.Count <= max + 1) return (names, 0);
        return (names.Take(max).ToList(), names.Count - max);
    }
}
