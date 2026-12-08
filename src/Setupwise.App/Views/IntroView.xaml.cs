using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Setupwise.App.ViewModels;

namespace Setupwise.App.Views;

/// <summary>
/// Animated welcome screen (R-23). Each time it becomes visible the entrance animation plays from the start:
/// logo, title and tagline, then the feature cards one after another, then the buttons. Only storyboards,
/// no per-frame code. With Windows animations off nothing is animated and the final state shows right away.
/// </summary>
public partial class IntroView : UserControl
{
    private static readonly PropertyPath OpacityPath = new(UIElement.OpacityProperty);

    private Storyboard? _entrance;
    private Storyboard? _drift;

    public IntroView()
    {
        InitializeComponent();
        IsVisibleChanged += OnIsVisibleChanged;
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
        {
            Stop();
            return;
        }

        if (DataContext is IntroViewModel { Animate: true })
        {
            // Hidden until the first animation frame; the cards only exist after the next layout pass.
            Stage.Opacity = 0;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, Play);
        }
        else
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => StartTourButton.Focus());
        }
    }

    private void Play()
    {
        Stop();
        if (!IsVisible) return;

        var entrance = new Storyboard();
        Animate(entrance, Logo, OpacityPath, 0, 1, delay: 0, duration: 400);
        var pop = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut };
        Logo.RenderTransform = new ScaleTransform(1, 1);
        Animate(entrance, Logo, Path(UIElement.RenderTransformProperty, ScaleTransform.ScaleXProperty), 0.55, 1, 0, 750, pop);
        Animate(entrance, Logo, Path(UIElement.RenderTransformProperty, ScaleTransform.ScaleYProperty), 0.55, 1, 0, 750, pop);

        Rise(entrance, Headline, delay: 300, distance: 24);
        Rise(entrance, Tagline, delay: 450, distance: 24);

        var delay = 700.0;
        for (var i = 0; i < FeatureList.Items.Count; i++)
        {
            if (FeatureList.ItemContainerGenerator.ContainerFromIndex(i) is not UIElement card) continue;
            Rise(entrance, card, delay, distance: 36);
            delay += 130;
        }
        Rise(entrance, Actions, delay + 150, distance: 16);

        var drift = new Storyboard();
        Drift(drift, Glow1, x: 120, y: 80, seconds: 13);
        Drift(drift, Glow2, x: -140, y: -90, seconds: 17);
        Drift(drift, Glow3, x: -90, y: 110, seconds: 11);

        Stage.Opacity = 1;
        entrance.Begin(this, HandoffBehavior.SnapshotAndReplace, isControllable: true);
        drift.Begin(this, HandoffBehavior.SnapshotAndReplace, isControllable: true);
        _entrance = entrance;
        _drift = drift;
        StartTourButton.Focus();
    }

    /// <summary>Removes all animated values, so every element is back at its final (base) state.</summary>
    private void Stop()
    {
        _entrance?.Stop(this);
        _drift?.Stop(this);
        _entrance = null;
        _drift = null;
        Stage.Opacity = 1;
    }

    /// <summary>Fades an element in while it slides up by <paramref name="distance"/> pixels.</summary>
    private static void Rise(Storyboard storyboard, UIElement element, double delay, double distance)
    {
        element.RenderTransform = new TranslateTransform();
        Animate(storyboard, element, OpacityPath, 0, 1, delay, 450);
        Animate(storyboard, element, Path(UIElement.RenderTransformProperty, TranslateTransform.YProperty), distance, 0, delay, 600);
    }

    /// <summary>
    /// Holds <paramref name="from"/> from time 0 until <paramref name="delay"/> (ms), then eases to <paramref name="to"/>.
    /// Starting at time 0 (instead of a BeginTime) keeps the element from flashing up before its turn.
    /// </summary>
    private static void Animate(Storyboard storyboard, UIElement target, PropertyPath property, double from, double to,
        double delay, double duration, IEasingFunction? ease = null)
    {
        var animation = new DoubleAnimationUsingKeyFrames();
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        if (delay > 0) animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay))));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay + duration)),
            ease ?? new CubicEase { EasingMode = EasingMode.EaseOut }));
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }

    /// <summary>Moves a background glow back and forth, slowly and forever (while the intro is open).</summary>
    private static void Drift(Storyboard storyboard, UIElement glow, double x, double y, double seconds)
    {
        glow.RenderTransform = new TranslateTransform();
        foreach (var (property, to) in new[] { (TranslateTransform.XProperty, x), (TranslateTransform.YProperty, y) })
        {
            var animation = new DoubleAnimation(0, to, TimeSpan.FromSeconds(property == TranslateTransform.XProperty ? seconds : seconds * 1.3))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Storyboard.SetTarget(animation, glow);
            Storyboard.SetTargetProperty(animation, Path(UIElement.RenderTransformProperty, property));
            storyboard.Children.Add(animation);
        }
    }

    private static PropertyPath Path(DependencyProperty transform, DependencyProperty property) =>
        new("(0).(1)", transform, property);
}
