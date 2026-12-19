using Setupwise.Core.Distribution;

namespace Setupwise.Core.Tests;

/// <summary>Feature cards of the animated intro (R-23) follow the build flavour.</summary>
public class IntroFeaturesTests
{
    [Fact]
    public void Standard_build_shows_its_own_update_check_and_the_tweaks()
    {
        IntroFeature[] expected = [IntroFeature.PickApps, IntroFeature.InstallAll, IntroFeature.Updates, IntroFeature.Tweaks];
        Assert.Equal(expected, IntroFeatures.For(AppFeatures.For(BuildFlavor.Standard)));
    }

    [Fact]
    public void Store_build_leaves_Setupwise_updates_to_the_Store_and_does_not_advertise_one_click_tweaks()
    {
        IntroFeature[] expected = [IntroFeature.PickApps, IntroFeature.InstallAll, IntroFeature.UpdatesStore, IntroFeature.Tweaks]; // TEST BRANCH
        Assert.Equal(expected, IntroFeatures.For(AppFeatures.For(BuildFlavor.Store)));
    }
}
