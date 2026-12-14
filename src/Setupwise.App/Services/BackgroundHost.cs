using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.App.ViewModels;
using Setupwise.Core.Background;
using Wpf.Ui.Controls;
using MenuItem = System.Windows.Controls.MenuItem;

namespace Setupwise.App.Services;

/// <summary>
/// Running in the background (R-24): keeps Setupwise in the notification area when the window closes (if the user
/// turned that on), looks for updates at the chosen interval, shows notifications and keeps the autostart value in
/// sync. Only the real app creates it; the UI test never does.
/// </summary>
public sealed class BackgroundHost : IAppNotifier, IDisposable
{
    private static readonly TimeSpan FirstCheckAfterSignIn = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(15);

    private readonly Window _window;
    private readonly MainViewModel _viewModel;
    private readonly AppSettings _settings;
    private readonly TrayIcon _tray;
    private readonly DispatcherTimer _timer;
    private Action? _notificationClicked;
    private bool _exiting;
    private bool _checking;

    public BackgroundHost(Window window, MainViewModel viewModel, AppSettings settings)
    {
        _window = window;
        _viewModel = viewModel;
        _settings = settings;

        _tray = new TrayIcon("Setupwise");
        _tray.Activated += (_, _) => ShowWindow();
        _tray.ContextMenuRequested += (_, _) => ShowMenu();
        _tray.NotificationClicked += (_, _) =>
        {
            ShowWindow();
            _notificationClicked?.Invoke();
            _notificationClicked = null;
            UpdateTray();
        };
        _tray.NotificationClosed += (_, _) => UpdateTray();

        _window.Closing += OnClosing;
        _window.IsVisibleChanged += (_, _) => UpdateTray();
        SystemActions.ExitRequested += OnExitRequested;
        if (Application.Current is { } app) app.SessionEnding += (_, _) => _exiting = true;
        viewModel.Background.Changed += (_, _) => ApplySettings();

        _timer = new DispatcherTimer { Interval = CheckEvery };
        _timer.Tick += async (_, _) => await TickAsync();
    }

    /// <summary>Shows the window, or with <paramref name="hidden"/> (start with Windows) only the icon.</summary>
    public void Start(bool hidden)
    {
        // Show the window first: with everything off the icon must not even flash up.
        if (!hidden) _window.Show();
        else _timer.Interval = FirstCheckAfterSignIn; // give the PC a moment after signing in before winget runs
        ApplySettings();
        _timer.Start();
    }

    /// <summary>Another start of Setupwise (Start menu, a .setupwise file) asked this one to come to the front.</summary>
    public void BringToFront() => ShowWindow();

    // ---------- IAppNotifier ----------

    public bool IsWindowVisible => _window.IsVisible && _window.WindowState != WindowState.Minimized;

    public bool IsWindowActive => IsWindowVisible && _window.IsActive;

    public void Show(AppNotification notification)
    {
        _notificationClicked = notification.Clicked;
        _tray.ShowNotification(notification.Title, notification.Text);
    }

    // ---------- Window ----------

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_exiting || !_settings.Background.RunInBackground) return; // closing really quits, as before
        e.Cancel = true;
        _window.Hide();
        if (_settings.BackgroundHintShown) return;
        _settings.BackgroundHintShown = true;
        _settings.Save();
        Show(new AppNotification(Loc.T("Notify_Hidden_Title"), Loc.T("Notify_Hidden_Text")));
    }

    private void ShowWindow()
    {
        if (!_window.IsVisible) _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
        _ = _viewModel.InitializeAsync(); // after a hidden start, winget's state is read now
    }

    private async Task ExitAsync()
    {
        if (_viewModel.IsRunning)
        {
            ShowWindow();
            if (!await _viewModel.Confirm(Loc.T("Tray_ExitRunning_Title"), Loc.T("Tray_ExitRunning_Text"), Loc.T("Tray_Exit"))) return;
        }
        SystemActions.Exit();
    }

    private void OnExitRequested(object? sender, EventArgs e) => _exiting = true;

    // ---------- Notification area ----------

    /// <summary>The icon shows while Setupwise may stay in the background, while the window is hidden, and for a notification.</summary>
    private void UpdateTray()
    {
        if (_exiting) return;
        _tray.IsVisible = _settings.Background.RunInBackground || !_window.IsVisible || _notificationClicked is not null;
    }

    private void ApplySettings()
    {
        UpdateTray();
        AutostartService.Apply(_settings.Background.WantsAutostart(AppPaths.Features.Autostart));
    }

    private void ShowMenu()
    {
        var menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        menu.Items.Add(new MenuItem { Header = Loc.T("Tray_Open"), Icon = new SymbolIcon(SymbolRegular.Open24), Command = new RelayCommand(ShowWindow) });
        menu.Items.Add(new MenuItem
        {
            Header = Loc.T("Tray_Updates"),
            Icon = new SymbolIcon(SymbolRegular.ArrowSync24),
            Command = new RelayCommand(() =>
            {
                ShowWindow();
                _viewModel.ShowUpdates();
            }),
        });
        menu.Items.Add(new Separator());
        menu.Items.Add(new MenuItem { Header = Loc.T("Tray_Exit"), Icon = new SymbolIcon(SymbolRegular.Power24), Command = new AsyncRelayCommand(ExitAsync) });
        // A menu that is not in the foreground would not close on a click somewhere else.
        menu.Opened += (_, _) =>
        {
            if (PresentationSource.FromVisual(menu) is HwndSource source) TrayIcon.BringToForeground(source.Handle);
        };
        menu.IsOpen = true;
    }

    // ---------- Background check for updates ----------

    private async Task TickAsync()
    {
        _timer.Interval = CheckEvery;
        var options = _settings.Background;
        // Only if the user asked for update notifications, and not while they look at the window.
        if (_checking || !options.NotifyUpdates || IsWindowVisible) return;
        if (!BackgroundSchedule.IsDue(_settings.LastUpdateCheck, options.UpdateInterval, DateTimeOffset.Now)) return;
        _checking = true;
        try
        {
            AppLog.Write("Background check for updates");
            await _viewModel.CheckForUpdatesAsync();
        }
        catch (Exception ex)
        {
            AppLog.Write($"Background check failed: {ex.Message}"); // never a notification for errors
        }
        finally
        {
            _checking = false;
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        SystemActions.ExitRequested -= OnExitRequested;
        _tray.Dispose();
    }
}
