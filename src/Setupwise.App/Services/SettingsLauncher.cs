using System.Diagnostics;
using Setupwise.App.Infrastructure;
using Setupwise.Core.Tweaks;

namespace Setupwise.App.Services;

/// <summary>Opens a Windows Settings page for a tweak (Store build, R-25). Anything but an ms-settings: page is refused.</summary>
public static class SettingsLauncher
{
    public static void Open(string uri)
    {
        var start = SettingsLinks.StartInfoFor(uri);
        if (start is null)
        {
            AppLog.Write($"Not a Windows Settings page, not opened: {uri}");
            return;
        }
        try
        {
            Process.Start(start)?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            AppLog.Write($"Could not open {uri}: {ex.Message}");
        }
    }
}
