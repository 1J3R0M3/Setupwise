using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Setupwise.Core.Tweaks;

/// <summary>
/// Opens Windows Settings pages for the tweaks in the Store build (R-25). Only <c>ms-settings:</c> URIs with a plain page
/// name are started – never a file, a program or any other URI scheme, even if tweaks.json were changed.
/// </summary>
public static partial class SettingsLinks
{
    public const string Scheme = "ms-settings:";

    /// <summary>"ms-settings:" followed by a page name of lower-case letters, digits and dashes, like Microsoft's list.</summary>
    public static bool IsAllowed(string? uri) => uri is not null && PageUri().IsMatch(uri);

    /// <summary>
    /// How to start the page: through the shell (that is how a URI reaches the Settings app), without arguments and
    /// without a working folder. Null for anything that is not an allowed Settings page.
    /// </summary>
    public static ProcessStartInfo? StartInfoFor(string? uri) =>
        IsAllowed(uri) ? new ProcessStartInfo { FileName = uri, UseShellExecute = true } : null;

    [GeneratedRegex("^ms-settings:[a-z0-9]+(-[a-z0-9]+)*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex PageUri();
}
