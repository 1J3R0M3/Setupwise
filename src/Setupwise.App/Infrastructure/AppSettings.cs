using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Setupwise.Core.Background;
using Setupwise.Core.Packages;

namespace Setupwise.App.Infrastructure;

public enum ThemeSetting { System, Light, Dark }

public sealed class AppSettings
{
    /// <summary>"system" or a language code such as "en" / "de".</summary>
    public string Language { get; set; } = "system";
    public ThemeSetting Theme { get; set; } = ThemeSetting.System;
    public bool LoadIcons { get; set; } = true;
    public bool CheckForAppUpdates { get; set; } = true;

    /// <summary>The update check also offers alpha/beta versions.</summary>
    public bool IncludePreReleases { get; set; }

    /// <summary>Navigation sections the user folded in ("catalog", "own").</summary>
    public List<string> CollapsedNavGroups { get; set; } = [];

    /// <summary>Updates the user skipped: package id → skipped version (shown again once a newer one appears).</summary>
    public Dictionary<string, string> SkippedUpdates
    {
        get;
        set => field = new Dictionary<string, string>(value ?? [], StringComparer.OrdinalIgnoreCase); // JSON drops the comparer
    } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>"Install for" / installation mode chosen per app in its context menu: package id → choice.</summary>
    public Dictionary<string, AppInstallChoice> AppChoices
    {
        get;
        set => field = new Dictionary<string, AppInstallChoice>(value ?? [], StringComparer.OrdinalIgnoreCase);
    } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The welcome tour was shown (finished or skipped) and does not start by itself again.</summary>
    public bool TourSeen { get; set; }

    /// <summary>Running in the background and notifications (R-24); all off until the user turns something on.</summary>
    public BackgroundOptions Background { get; set; } = BackgroundOptions.Off;

    /// <summary>The user saw the "Notifications and background" card once (after the intro, or once after updating).</summary>
    public bool BackgroundSetupDone { get; set; }

    /// <summary>The one-time notification "Setupwise keeps running in the notification area" was shown.</summary>
    public bool BackgroundHintShown { get; set; }

    /// <summary>Ids of apps whose pending update the user already saw or was told about (never reported twice).</summary>
    public List<string> KnownUpdates { get; set; } = [];

    /// <summary>Newest Setupwise version the user already saw or was told about.</summary>
    public string? KnownAppVersion { get; set; }

    /// <summary>When winget was last asked for updates; the background check waits for the chosen interval.</summary>
    public DateTimeOffset? LastUpdateCheck { get; set; }

    /// <summary>winget options for install/upgrade (Settings → Installation).</summary>
    public InstallOptions Install { get; set; } = InstallOptions.Default;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Options) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            AppLog.Write($"Settings could not be read, using defaults: {ex.Message}");
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.RoamingData);
            File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(this, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write($"Settings could not be saved: {ex.Message}");
        }
    }
}
