using Setupwise.Core.Catalog;
using Setupwise.Core.Tweaks;

namespace Setupwise.Core.Tests;

/// <summary>Windows tweaks (R-19) and their Windows Settings pages for the Store build (R-25).</summary>
public class TweakTests
{
    private static TweakCatalog Shipped()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "tweaks.json"));
        return TweakLoader.Load(stream);
    }

    [Fact]
    public void Shipped_tweaks_are_valid_and_translated()
    {
        var catalog = Shipped();

        Assert.Empty(TweakLoader.Validate(catalog));
        Assert.NotEmpty(catalog.Tweaks);
        Assert.All(catalog.Tweaks, t => Assert.True(t.Name.Values.ContainsKey("de") && t.Description?.Values.ContainsKey("de") == true, t.Id));
        Assert.All(catalog.Categories, c => Assert.Contains(catalog.Tweaks, t => t.Category == c.Id));
    }

    [Fact]
    public void Nothing_that_weakens_security_is_shipped()
    {
        // R-19: no Defender, SmartScreen, UAC or Windows Update switches.
        var paths = Shipped().Tweaks.SelectMany(t => t.Registry).Select(r => r.Path + "\\" + r.Name).ToList();
        Assert.DoesNotContain(paths, p => p.Contains("Defender", StringComparison.OrdinalIgnoreCase)
                                          || p.Contains("SmartScreen", StringComparison.OrdinalIgnoreCase)
                                          || p.Contains("EnableLUA", StringComparison.OrdinalIgnoreCase)
                                          || p.Contains("WindowsUpdate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validation_finds_broken_entries()
    {
        var catalog = TweakLoader.Load("""
            {
              "categories": [ { "id": "c", "name": "C" } ],
              "tweaks": [
                { "id": "a", "category": "c", "name": "A", "registry": [ { "path": "HKXX\\Software", "name": "V", "type": "DWord", "apply": "x", "undo": "1" } ] },
                { "id": "a", "category": "missing", "name": "B", "registry": [] }
              ]
            }
            """);

        var errors = string.Join("\n", TweakLoader.Validate(catalog));

        Assert.Contains("unknown registry hive", errors, StringComparison.Ordinal);
        Assert.Contains("is not a number", errors, StringComparison.Ordinal);
        Assert.Contains("used twice", errors, StringComparison.Ordinal);
        Assert.Contains("unknown category", errors, StringComparison.Ordinal);
        Assert.Contains("changes nothing", errors, StringComparison.Ordinal);
    }

    private static Tweak Sample(bool restartExplorer = false) => new()
    {
        Id = "demo",
        Category = "c",
        Name = new LocalizedText(new Dictionary<string, string> { ["en"] = "Demo" }),
        RestartExplorer = restartExplorer,
        Registry =
        [
            new RegistryChange { Path = @"HKCU\Software\Demo", Name = "Count", Type = "DWord", Apply = "0", Undo = "1" },
            new RegistryChange { Path = @"HKLM\SOFTWARE\Policies\Demo", Name = "Text", Type = "String", Apply = "it's on", Undo = null },
        ],
    };

    [Fact]
    public void Apply_script_sets_every_value_and_quotes_safely()
    {
        var script = TweakScript.Build([Sample()], undo: false, restorePoint: true);

        Assert.Contains("Checkpoint-Computer", script, StringComparison.Ordinal);
        Assert.Contains(@"'Registry::HKEY_CURRENT_USER\Software\Demo'", script, StringComparison.Ordinal);
        Assert.Contains("-Name 'Count' -PropertyType DWord -Value 0 ", script, StringComparison.Ordinal);
        Assert.Contains("-Value 'it''s on'", script, StringComparison.Ordinal); // single quote doubled
        Assert.DoesNotContain("Remove-ItemProperty", script, StringComparison.Ordinal);
        Assert.DoesNotContain("explorer", script, StringComparison.Ordinal);
        Assert.EndsWith("exit $failed" + Environment.NewLine, script, StringComparison.Ordinal);
    }

    [Fact]
    public void Undo_script_restores_or_deletes_values()
    {
        var script = TweakScript.Build([Sample(restartExplorer: true)], undo: true, restorePoint: false);

        Assert.Contains("-Name 'Count' -PropertyType DWord -Value 1 ", script, StringComparison.Ordinal);
        Assert.Contains(@"Remove-ItemProperty -LiteralPath 'Registry::HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Demo' -Name 'Text'", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Checkpoint-Computer", script, StringComparison.Ordinal);
        Assert.Contains("Stop-Process -Name explorer", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_current_user_values_work_without_admin_rights()
    {
        Assert.True(Sample().NeedsAdministrator);
        Assert.False(Sample().Registry[0].NeedsAdministrator);
        Assert.Equal(@"HKEY_USERS\.Default\Control Panel", TweakScript.ExpandHive(@"HKU\.Default\Control Panel"));
    }

    [Theory]
    [InlineData("0", "it's on", TweakState.On)]
    [InlineData("1", null, TweakState.Off)]
    [InlineData("0", null, TweakState.Partly)]
    public void State_is_read_from_the_registry(string? count, string? text, TweakState expected)
    {
        string? Read(string path, string name) => name == "Count" ? count : text;
        Assert.Equal(expected, TweakStates.Evaluate(Sample(), Read));
    }

    [Fact]
    public void Every_settings_link_is_an_ms_settings_page()
    {
        var withPage = Shipped().Tweaks.Where(t => t.SettingsUri is not null).ToList();

        Assert.NotEmpty(withPage);
        Assert.All(withPage, t =>
        {
            Assert.StartsWith("ms-settings:", t.SettingsUri, StringComparison.Ordinal);
            Assert.True(SettingsLinks.IsAllowed(t.SettingsUri), t.Id);
            Assert.False(t.FullVersionOnly, t.Id);
        });
    }

    [Fact]
    public void Tweaks_without_a_settings_page_are_full_version_only_in_the_Store()
    {
        var catalog = Shipped();
        var fullOnly = catalog.Tweaks.Where(t => t.FullVersionOnly).Select(t => t.Id).ToList();

        Assert.All(catalog.Tweaks.Where(t => t.SettingsUri is null), t => Assert.True(t.FullVersionOnly, t.Id));
        Assert.All(catalog.Tweaks.Where(t => t.SettingsWindows11Only), t => Assert.NotNull(t.SettingsUri));
        // Switches that Windows Settings does not offer (checked against Microsoft's list and on Windows 11, docs/store.md).
        // The activity history page is gone in current Windows 11: its URI only opens the Settings home page.
        Assert.Contains("activity-history", fullOnly);
        Assert.Contains("detailed-bsod", fullOnly);
        Assert.Contains("verbose-logon", fullOnly);
    }

    [Theory]
    [InlineData("ms-settings:taskbar")]
    [InlineData("ms-settings:privacy-feedback")]
    [InlineData("ms-settings:easeofaccess-keyboard")]
    public void Settings_pages_are_started_through_the_shell_and_nothing_else(string uri)
    {
        var start = SettingsLinks.StartInfoFor(uri);

        Assert.NotNull(start);
        Assert.Equal(uri, start.FileName);
        Assert.True(start.UseShellExecute);
        Assert.Empty(start.Arguments);
        Assert.Empty(start.WorkingDirectory);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ms-settings:")]
    [InlineData("ms-settings:-taskbar")]
    [InlineData("MS-SETTINGS:taskbar")]
    [InlineData("ms-settings:taskbar\n")]
    [InlineData("ms-settings:taskbar?x=1")]
    [InlineData("ms-settings:../cmd")]
    [InlineData("ms-settings:taskbar & calc")]
    [InlineData("https://example.com")]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    [InlineData(@"C:\Windows\System32\cmd.exe")]
    [InlineData("cmd.exe")]
    [InlineData("ms-settings-other:taskbar")]
    [InlineData(" ms-settings:taskbar")]
    public void Anything_else_is_never_started(string? uri)
    {
        Assert.False(SettingsLinks.IsAllowed(uri));
        Assert.Null(SettingsLinks.StartInfoFor(uri));
    }

    [Fact]
    public void Validation_rejects_other_links()
    {
        var catalog = TweakLoader.Load("""
            {
              "categories": [ { "id": "c", "name": { "en": "C" } } ],
              "tweaks": [
                { "id": "a", "category": "c", "name": { "en": "A" }, "settingsUri": "https://example.com",
                  "registry": [ { "path": "HKCU\\X", "name": "V", "type": "DWord", "apply": "1", "undo": "0" } ] },
                { "id": "b", "category": "c", "name": { "en": "B" }, "settingsWindows11Only": true,
                  "registry": [ { "path": "HKCU\\X", "name": "W", "type": "DWord", "apply": "1", "undo": "0" } ] }
              ]
            }
            """);

        var errors = TweakLoader.Validate(catalog);

        Assert.Contains(errors, e => e.Contains("'a'", StringComparison.Ordinal) && e.Contains("ms-settings", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("'b'", StringComparison.Ordinal) && e.Contains("settingsWindows11Only", StringComparison.Ordinal));
    }
}
