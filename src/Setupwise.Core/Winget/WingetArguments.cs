using Setupwise.Core.Packages;

namespace Setupwise.Core.Winget;

/// <summary>Builds winget command lines. Pure functions, so every option is unit-tested.</summary>
public static class WingetArguments
{
    public const string Source = "winget";

    /// <summary>Admin setting that allows --ignore-security-hash.</summary>
    public const string HashOverrideSetting = "InstallerHashOverride";

    /// <summary>Admin setting that allows --ignore-local-archive-malware-scan.</summary>
    public const string MalwareScanOverrideSetting = "LocalArchiveMalwareScanOverride";

    private static readonly string[] Agreements = ["--accept-source-agreements", "--disable-interactivity"];

    public static IReadOnlyList<string> Operation(string packageId, OperationKind kind, InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return kind switch
        {
            OperationKind.Uninstall => Uninstall(packageId, options),
            OperationKind.Repair => Repair(packageId, options),
            _ => InstallOrUpgrade(packageId, kind, options),
        };
    }

    private static List<string> InstallOrUpgrade(string packageId, OperationKind kind, InstallOptions options)
    {
        var args = Start(kind == OperationKind.Upgrade ? "upgrade" : "install", packageId, options);

        switch (options.Scope)
        {
            case InstallScope.User: args.AddRange(["--scope", "user"]); break;
            case InstallScope.Machine: args.AddRange(["--scope", "machine"]); break;
        }

        switch (options.Architecture)
        {
            case InstallArchitecture.X64: args.AddRange(["--architecture", "x64"]); break;
            case InstallArchitecture.X86: args.AddRange(["--architecture", "x86"]); break;
            case InstallArchitecture.Arm64: args.AddRange(["--architecture", "arm64"]); break;
        }

        if (!string.IsNullOrWhiteSpace(options.Locale)) args.AddRange(["--locale", options.Locale.Trim()]);
        if (options.Force) args.Add("--force");
        if (options.SkipDependencies) args.Add("--skip-dependencies");
        if (options.IgnoreSecurityHash) args.Add("--ignore-security-hash");
        if (options.IgnoreLocalArchiveMalwareScan) args.Add("--ignore-local-archive-malware-scan");

        args.Add("--accept-package-agreements");
        AddAgreements(args, options);
        return args;
    }

    /// <summary>
    /// "winget uninstall". Only silent/interactive and --force apply. --scope is a filter for the installed copy there,
    /// so the install setting is not passed (it could miss an app installed the other way). No
    /// --accept-package-agreements: uninstall does not know that option.
    /// </summary>
    private static List<string> Uninstall(string packageId, InstallOptions options)
    {
        var args = Start("uninstall", packageId, options);
        if (options.Force) args.Add("--force");
        AddAgreements(args, options);
        return args;
    }

    /// <summary>
    /// "winget repair" runs the repair of the installed app's installer. Scope, architecture and language are left to
    /// winget, so it matches the installed copy; repair has no --skip-dependencies.
    /// </summary>
    private static List<string> Repair(string packageId, InstallOptions options)
    {
        var args = Start("repair", packageId, options);
        if (options.Force) args.Add("--force");
        if (options.IgnoreSecurityHash) args.Add("--ignore-security-hash");
        if (options.IgnoreLocalArchiveMalwareScan) args.Add("--ignore-local-archive-malware-scan");
        args.Add("--accept-package-agreements");
        AddAgreements(args, options);
        return args;
    }

    private static List<string> Start(string command, string packageId, InstallOptions options)
    {
        var args = new List<string> { command, "--id", packageId, "--exact", "--source", Source };
        switch (options.Mode)
        {
            case InstallMode.Silent: args.Add("--silent"); break;
            case InstallMode.Interactive: args.Add("--interactive"); break;
        }
        return args;
    }

    // --disable-interactivity only concerns winget's own prompts; to be safe it is left out
    // when the user explicitly wants to see the installer.
    private static void AddAgreements(List<string> args, InstallOptions options) =>
        args.AddRange(options.Mode == InstallMode.Interactive ? ["--accept-source-agreements"] : Agreements);

    public static IReadOnlyList<string> UpgradeList(InstallOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var args = new List<string> { "upgrade", "--source", Source };
        if (options.IncludeUnknownUpdates) args.Add("--include-unknown");
        args.AddRange(Agreements);
        return args;
    }

    /// <summary>
    /// Excludes the app from updates. A blocking pin stops "winget upgrade" for this app altogether, also
    /// for a single explicit upgrade (a plain pin only affects "upgrade --all"). "--force" replaces an
    /// existing pin of another type instead of failing.
    /// </summary>
    public static IReadOnlyList<string> PinAdd(string packageId) =>
        ["pin", "add", "--id", packageId, "--exact", "--source", Source, "--blocking", "--force", .. Agreements];

    public static IReadOnlyList<string> PinRemove(string packageId) =>
        ["pin", "remove", "--id", packageId, "--exact", "--source", Source, .. Agreements];

    public static IReadOnlyList<string> PinList() => ["pin", "list", "--source", Source, .. Agreements];

    /// <summary>"winget settings --enable X" – must run elevated.</summary>
    public static IReadOnlyList<string> EnableAdminSetting(string setting) => ["settings", "--enable", setting];
}
