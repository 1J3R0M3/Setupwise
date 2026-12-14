using Setupwise.Core.Background;
using Setupwise.Core.Icons;

namespace Setupwise.Core.Tests;

/// <summary>Running in the background and notifications (R-24).</summary>
public class BackgroundTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Everything_is_off_until_the_user_turns_it_on()
    {
        var off = BackgroundOptions.Off;
        Assert.False(off.RunInBackground);
        Assert.False(off.StartWithWindows);
        Assert.False(off.NotifyUpdates);
        Assert.False(off.NotifyRunFinished);
        Assert.Equal(off, new BackgroundOptions());
    }

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, true, false, false)] // the Store build cannot start with Windows this way
    [InlineData(false, true, true, false)] // no autostart without staying in the background
    [InlineData(true, false, true, false)]
    public void Autostart_needs_background_mode_and_a_build_that_supports_it(bool background, bool autostart, bool supported, bool expected) =>
        Assert.Equal(expected, new BackgroundOptions { RunInBackground = background, StartWithWindows = autostart }.WantsAutostart(supported));

    [Fact]
    public void A_check_is_due_when_there_was_none_yet() =>
        Assert.True(BackgroundSchedule.IsDue(null, UpdateCheckInterval.Weekly, Now));

    [Theory]
    [InlineData(UpdateCheckInterval.EveryFourHours, 3, false)]
    [InlineData(UpdateCheckInterval.EveryFourHours, 4, true)]
    [InlineData(UpdateCheckInterval.Daily, 23, false)]
    [InlineData(UpdateCheckInterval.Daily, 24, true)]
    [InlineData(UpdateCheckInterval.Weekly, 24 * 6, false)]
    [InlineData(UpdateCheckInterval.Weekly, 24 * 7, true)]
    public void A_check_is_due_once_the_interval_has_passed(UpdateCheckInterval interval, int hoursAgo, bool expected) =>
        Assert.Equal(expected, BackgroundSchedule.IsDue(Now.AddHours(-hoursAgo), interval, Now));

    [Fact]
    public void A_check_in_the_future_after_the_clock_was_set_back_does_not_block_checks() =>
        Assert.True(BackgroundSchedule.IsDue(Now.AddDays(30), UpdateCheckInterval.Daily, Now));

    [Fact]
    public void Only_updates_the_user_does_not_know_yet_are_reported()
    {
        var unseen = UpdateNotifications.Unseen(["Mozilla.Firefox", "7zip.7zip", "VideoLAN.VLC"], ["mozilla.firefox"]);
        Assert.Equal(["7zip.7zip", "VideoLAN.VLC"], unseen);
    }

    [Fact]
    public void Nothing_is_reported_twice_and_duplicates_count_once() =>
        Assert.Equal(["Git.Git"], UpdateNotifications.Unseen(["Git.Git", "git.git"], []));

    [Fact]
    public void An_app_that_was_updated_meanwhile_is_reported_again_on_its_next_update()
    {
        // First check: Firefox and 7-Zip have updates, the user gets told about both.
        var known = UpdateNotifications.Remember(["Mozilla.Firefox", "7zip.7zip"]);
        // The user updates Firefox; the next check only finds 7-Zip, which stays known.
        known = UpdateNotifications.Remember(["7zip.7zip"]);
        Assert.Empty(UpdateNotifications.Unseen(["7zip.7zip"], known));
        // A later Firefox update is new again.
        Assert.Equal(["Mozilla.Firefox"], UpdateNotifications.Unseen(["Mozilla.Firefox", "7zip.7zip"], known));
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(3, 3, 0)]
    [InlineData(4, 4, 0)] // "A, B, C and 1 more" is not shorter than "A, B, C, D"
    [InlineData(5, 3, 2)]
    [InlineData(12, 3, 9)]
    public void Long_lists_are_shortened_for_the_notification(int count, int shown, int more)
    {
        var names = Enumerable.Range(1, count).Select(i => $"App {i}").ToList();
        var result = UpdateNotifications.Shorten(names);
        Assert.Equal(names.Take(shown), result.Names);
        Assert.Equal(more, result.More);
    }

    [Theory]
    [InlineData(new string[0], false, false, null)]
    [InlineData(new[] { "--background" }, true, false, null)]
    [InlineData(new[] { "--RESTART", @"C:\Users\me\PC.setupwise" }, false, true, @"C:\Users\me\PC.setupwise")]
    [InlineData(new[] { "notes.txt", "b.SETUPWISE", "c.setupwise" }, false, false, "b.SETUPWISE")]
    public void Command_line_is_read(string[] args, bool background, bool restart, string? file) =>
        Assert.Equal(new StartupArguments(background, restart, file), StartupArguments.Parse(args));

    [Fact]
    public void Autostart_starts_this_executable_hidden()
    {
        const string exe = @"C:\Program Files\Setupwise\Setupwise.exe";
        Assert.Equal("\"C:\\Program Files\\Setupwise\\Setupwise.exe\" --background", Autostart.Command(exe));
        Assert.True(Autostart.IsCurrent(Autostart.Command(exe), exe));
        Assert.True(Autostart.IsCurrent(" \"c:\\program files\\setupwise\\setupwise.exe\" --background ", exe));
        Assert.False(Autostart.IsCurrent(Autostart.Command(@"D:\Old\Setupwise.exe"), exe)); // a moved portable copy
        Assert.False(Autostart.IsCurrent(null, exe));
    }

    [Theory]
    [InlineData(16, 16)]
    [InlineData(18, 20)] // the next bigger image, scaled down by Windows
    [InlineData(32, 32)]
    [InlineData(300, 256)] // all smaller: the biggest one
    public void The_best_icon_image_is_picked(int wanted, int expected)
    {
        var ico = BuildIco(16, 20, 32, 256);
        Assert.Equal(expected, IcoFile.Pick(ico, wanted)?.Size);
    }

    [Fact]
    public void The_real_app_icon_has_a_small_and_a_large_image()
    {
        var ico = File.ReadAllBytes(Path.Combine(RepositoryRoot(), "assets", "setupwise.ico"));
        Assert.Equal(16, IcoFile.Pick(ico, 16)?.Size);
        Assert.Equal(32, IcoFile.Pick(ico, 32)?.Size);
        Assert.True(IcoFile.Pick(ico, 48)?.Size >= 48);
    }

    [Fact]
    public void Broken_icon_data_is_rejected()
    {
        Assert.Null(IcoFile.Pick([], 16));
        Assert.Null(IcoFile.Pick([0, 0, 2, 0, 1, 0], 16)); // a cursor file, not an icon
        Assert.Null(IcoFile.Pick([0, 0, 1, 0, 5, 0, 1, 2], 16)); // claims five images, has none
    }

    /// <summary>An icon file with one empty 4-byte image per size.</summary>
    private static byte[] BuildIco(params int[] sizes)
    {
        var data = new List<byte> { 0, 0, 1, 0, (byte)sizes.Length, 0 };
        var offset = 6 + (16 * sizes.Length);
        foreach (var size in sizes)
        {
            data.AddRange([(byte)(size == 256 ? 0 : size), (byte)(size == 256 ? 0 : size), 0, 0, 1, 0, 32, 0]);
            data.AddRange(BitConverter.GetBytes(4));
            data.AddRange(BitConverter.GetBytes(offset));
            offset += 4;
        }
        foreach (var _ in sizes) data.AddRange([1, 2, 3, 4]);
        return [.. data];
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Setupwise.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (Setupwise.slnx) not found.");
    }
}
