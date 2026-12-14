using System.Windows;
using Setupwise.App.Infrastructure;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace Setupwise.App.Services;

public static class ThemeService
{
    public static void Apply(Window window, ThemeSetting setting)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (setting == ThemeSetting.System)
        {
            ApplicationThemeManager.ApplySystemTheme(true);
            SystemThemeWatcher.Watch(window, WindowBackdropType.Mica, true);
        }
        else
        {
            // WPF-UI throws in UnWatch for a window that is not loaded yet, which is the case at startup
            // (App.OnStartup applies the saved theme before window.Show()). Such a window was never watched:
            // Watch is only called by an earlier Apply, and at startup Apply runs once.
            if (window.IsLoaded) SystemThemeWatcher.UnWatch(window);
            ApplicationThemeManager.Apply(
                setting == ThemeSetting.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light,
                WindowBackdropType.Mica,
                true);
        }
    }
}
