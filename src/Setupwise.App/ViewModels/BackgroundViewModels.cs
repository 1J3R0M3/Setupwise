using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Setupwise.App.Infrastructure;
using Setupwise.App.Localization;
using Setupwise.Core.Background;

namespace Setupwise.App.ViewModels;

/// <summary>A Windows notification of Setupwise (R-24). <paramref name="Clicked"/> runs after the window came to the front.</summary>
public sealed record AppNotification(string Title, string Text, Action? Clicked = null);

/// <summary>Shows notifications; set by the app (the UI test has none, so it never notifies).</summary>
public interface IAppNotifier
{
    /// <summary>The window is on screen (not hidden in the notification area, not minimized).</summary>
    bool IsWindowVisible { get; }

    /// <summary>The window is on screen and the user works in it.</summary>
    bool IsWindowActive { get; }

    void Show(AppNotification notification);
}

/// <summary>
/// The switches for running in the background and notifications (R-24), shared by the first-start card and the
/// settings page. Every change is saved right away.
/// </summary>
public sealed partial class BackgroundOptionsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly bool _loading;

    public BackgroundOptionsViewModel(AppSettings settings, bool autostartSupported)
    {
        _settings = settings;
        ShowAutostart = autostartSupported;
        IntervalOptions =
        [
            new(UpdateCheckInterval.EveryFourHours, Loc.T("Background_Interval_FourHours")),
            new(UpdateCheckInterval.Daily, Loc.T("Background_Interval_Daily")),
            new(UpdateCheckInterval.Weekly, Loc.T("Background_Interval_Weekly")),
        ];

        _loading = true;
        var o = settings.Background;
        RunInBackground = o.RunInBackground;
        StartWithWindows = o.StartWithWindows && o.RunInBackground;
        NotifyUpdates = o.NotifyUpdates;
        NotifyRunFinished = o.NotifyRunFinished;
        SelectedInterval = IntervalOptions.FirstOrDefault(c => c.Value == o.UpdateInterval) ?? IntervalOptions[1];
        _loading = false;
    }

    /// <summary>Raised after every change, e.g. to show the icon or to write the autostart value.</summary>
    public event EventHandler? Changed;

    /// <summary>Starting with Windows exists only in the installer/zip build.</summary>
    public bool ShowAutostart { get; }

    public IReadOnlyList<Choice<UpdateCheckInterval>> IntervalOptions { get; }

    [ObservableProperty] public partial bool RunInBackground { get; set; }
    [ObservableProperty] public partial bool StartWithWindows { get; set; }
    [ObservableProperty] public partial bool NotifyUpdates { get; set; }
    [ObservableProperty] public partial bool NotifyRunFinished { get; set; }
    [ObservableProperty] public partial Choice<UpdateCheckInterval> SelectedInterval { get; set; }

    partial void OnRunInBackgroundChanged(bool value)
    {
        if (!value) StartWithWindows = false; // starting hidden makes no sense without the background mode
        Save();
    }

    partial void OnStartWithWindowsChanged(bool value) => Save();
    partial void OnNotifyUpdatesChanged(bool value) => Save();
    partial void OnNotifyRunFinishedChanged(bool value) => Save();
    partial void OnSelectedIntervalChanged(Choice<UpdateCheckInterval> value) => Save();

    private void Save()
    {
        if (_loading) return;
        var options = new BackgroundOptions
        {
            RunInBackground = RunInBackground,
            StartWithWindows = StartWithWindows && RunInBackground,
            NotifyUpdates = NotifyUpdates,
            UpdateInterval = SelectedInterval?.Value ?? UpdateCheckInterval.Daily,
            NotifyRunFinished = NotifyRunFinished,
        };
        if (options == _settings.Background) return;
        _settings.Background = options;
        _settings.Save();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// The card "Notifications and background" (R-24): shown once after the intro, and once to users who update from a
/// version without it. Everything is off; the user decides what to turn on.
/// </summary>
public sealed partial class BackgroundSetupViewModel : ObservableObject
{
    private readonly AppSettings _settings;

    public BackgroundSetupViewModel(AppSettings settings, BackgroundOptionsViewModel options)
    {
        _settings = settings;
        Options = options;
    }

    public BackgroundOptionsViewModel Options { get; }

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    /// <summary>Opens the card unless the user has seen it already.</summary>
    public void OpenIfNeeded()
    {
        if (!_settings.BackgroundSetupDone) IsOpen = true;
    }

    /// <summary>Opens the card in any case (UI test).</summary>
    public void Open() => IsOpen = true;

    /// <summary>"Done" and Esc: the choices are already saved; the card does not come back.</summary>
    [RelayCommand]
    private void Done()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _settings.BackgroundSetupDone = true;
        _settings.Save();
    }
}
