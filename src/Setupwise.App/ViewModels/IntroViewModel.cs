using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Setupwise.App.Localization;
using Setupwise.Core.Distribution;
using Wpf.Ui.Controls;

namespace Setupwise.App.ViewModels;

/// <summary>One feature card of the intro.</summary>
public sealed record IntroFeatureCard(SymbolRegular Symbol, string Title, string Text);

/// <summary>
/// Animated welcome screen on the very first start (R-23), shown before the welcome tour.
/// Can be watched again from the settings.
/// </summary>
public sealed partial class IntroViewModel : ObservableObject
{
    private readonly Action _startTour;
    private readonly Action _getStarted;

    /// <param name="startTour">"Take the short tour": starts the welcome tour.</param>
    /// <param name="getStarted">"Get started" and Esc: remember that the tour was seen, so nothing starts again.</param>
    public IntroViewModel(AppFeatures features, Action startTour, Action getStarted)
    {
        _startTour = startTour;
        _getStarted = getStarted;
        Features = IntroFeatures.For(features).Select(Card).ToList();
    }

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    /// <summary>Play the animations; off when Windows animations are turned off (and in the UI test).</summary>
    public bool Animate { get; set; } = SystemParameters.ClientAreaAnimation;

    public IReadOnlyList<IntroFeatureCard> Features { get; }

    /// <summary>Shows the intro; each time it opens, the animation plays from the start.</summary>
    [RelayCommand]
    public void Open() => IsOpen = true;

    [RelayCommand]
    private void StartTour()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _startTour();
    }

    [RelayCommand]
    private void GetStarted()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _getStarted();
    }

    private static IntroFeatureCard Card(IntroFeature feature) => feature switch
    {
        IntroFeature.PickApps => new(SymbolRegular.AppsAddIn24, Loc.T("Intro_Pick_Title"), Loc.T("Intro_Pick_Text")),
        IntroFeature.InstallAll => new(SymbolRegular.ArrowDownload24, Loc.T("Intro_Install_Title"), Loc.T("Intro_Install_Text")),
        IntroFeature.Updates => new(SymbolRegular.ArrowSync24, Loc.T("Intro_Updates_Title"), Loc.T("Intro_Updates_Text")),
        IntroFeature.UpdatesStore => new(SymbolRegular.ArrowSync24, Loc.T("Intro_Updates_Title"), Loc.T("Intro_UpdatesStore_Text")),
        IntroFeature.Tweaks => new(SymbolRegular.WrenchScrewdriver24, Loc.T("Intro_Tweaks_Title"), Loc.T("Intro_Tweaks_Text")),
        _ => throw new ArgumentOutOfRangeException(nameof(feature), feature, null),
    };
}
