namespace Setupwise.Core.Background;

/// <summary>Command line of Setupwise.</summary>
/// <param name="Background">Started by Windows at sign-in: stay hidden in the notification area (R-24).</param>
/// <param name="Restart">Started by "Restart" (language, administrator): wait until the old instance has closed.</param>
/// <param name="SelectionFile">A <c>*.setupwise</c> file to open, e.g. from a double-click.</param>
public sealed record StartupArguments(bool Background, bool Restart, string? SelectionFile)
{
    public const string BackgroundSwitch = "--background";
    public const string RestartSwitch = "--restart";

    public static StartupArguments Parse(IEnumerable<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        bool background = false, restart = false;
        string? file = null;
        foreach (var arg in args)
        {
            if (string.Equals(arg, BackgroundSwitch, StringComparison.OrdinalIgnoreCase)) background = true;
            else if (string.Equals(arg, RestartSwitch, StringComparison.OrdinalIgnoreCase)) restart = true;
            else if (file is null && arg.EndsWith(Selection.SelectionFile.Extension, StringComparison.OrdinalIgnoreCase)) file = arg;
        }
        return new StartupArguments(background, restart, file);
    }
}

/// <summary>The "Run" registry value that starts Setupwise when the user signs in (installer/zip build only).</summary>
public static class Autostart
{
    /// <summary>Below HKEY_CURRENT_USER: only the current user, no administrator rights needed.</summary>
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public const string ValueName = "Setupwise";

    public static string Command(string executable)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        return $"\"{executable}\" {StartupArguments.BackgroundSwitch}";
    }

    /// <summary>True if the stored value starts exactly this executable (a moved portable copy needs a new value).</summary>
    public static bool IsCurrent(string? storedCommand, string executable) =>
        string.Equals(storedCommand?.Trim(), Command(executable), StringComparison.OrdinalIgnoreCase);
}
