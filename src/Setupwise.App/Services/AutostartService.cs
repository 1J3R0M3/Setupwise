using System.IO;
using System.Security;
using Microsoft.Win32;
using Setupwise.App.Infrastructure;
using Setupwise.Core.Background;

namespace Setupwise.App.Services;

/// <summary>Writes or removes the "Run" value that starts Setupwise hidden at sign-in (R-24, installer/zip build only).</summary>
public static class AutostartService
{
    /// <summary>Makes the registry match the setting. Only touches a value that starts this very executable when removing.</summary>
    public static void Apply(bool enabled)
    {
        if (!AppPaths.Features.Autostart || Environment.ProcessPath is not { } exe) return;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(Autostart.RunKey, writable: true);
            var current = key.GetValue(Autostart.ValueName) as string;
            if (enabled)
            {
                // Also repairs the value after a portable copy was moved.
                if (Autostart.IsCurrent(current, exe)) return;
                key.SetValue(Autostart.ValueName, Autostart.Command(exe), RegistryValueKind.String);
                AppLog.Write("Start with Windows turned on");
            }
            else if (Autostart.IsCurrent(current, exe))
            {
                key.DeleteValue(Autostart.ValueName, throwOnMissingValue: false);
                AppLog.Write("Start with Windows turned off");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            AppLog.Write($"Start with Windows could not be changed: {ex.Message}");
        }
    }
}
