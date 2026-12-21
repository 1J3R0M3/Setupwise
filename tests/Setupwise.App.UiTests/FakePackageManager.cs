using Setupwise.Core.Packages;

namespace Setupwise.App.UiTests;

/// <summary>Deterministic data instead of winget, so screenshots always look the same.</summary>
internal sealed class FakePackageManager : IPackageManager
{
    private readonly HashSet<string> _uninstalled = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<PackageSearchResult> SearchResults { get; init; } =
    [
        new("Microsoft.VisualStudioCode", "Microsoft Visual Studio Code", "1.104.2"),
        new("Microsoft.VisualStudioCode.Insiders", "Microsoft Visual Studio Code Insiders", "1.105.0"),
        new("VSCodium.VSCodium", "VSCodium", "1.104.26"),
        new("Anysphere.Cursor", "Cursor", "1.7.2"),
    ];

    public IReadOnlyList<InstalledPackage> Installed { get; init; } =
    [
        new("VideoLAN.VLC", "VLC media player", "3.0.21", null),
        new("7zip.7zip", "7-Zip", "25.01", null),
        new("Mozilla.Firefox.de", "Mozilla Firefox (de)", "142.0", "143.0.1"),
    ];

    public IReadOnlyList<InstalledPackage> Upgrades { get; init; } =
    [
        new("Mozilla.Firefox.de", "Mozilla Firefox (de)", "142.0", "143.0.1"),
        new("Microsoft.PowerShell", "PowerShell 7", "7.5.2", "7.5.3"),
    ];

    /// <summary>For apps without a homepage in the catalog; only used to load icons.</summary>
    public IReadOnlyDictionary<string, Uri> Homepages { get; init; } = new Dictionary<string, Uri>();

    public IReadOnlyList<string> Pinned { get; init; } = ["7zip.7zip"];

    public Task<IReadOnlyList<PackageSearchResult>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
        Task.FromResult(SearchResults);

    public Task<IReadOnlyList<InstalledPackage>> GetInstalledAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<InstalledPackage>>(Installed.Where(p => !_uninstalled.Contains(p.Id)).ToList());

    public Task<IReadOnlyList<InstalledPackage>> GetUpgradesAsync(InstallOptions options, CancellationToken cancellationToken = default) =>
        Task.FromResult(Upgrades);

    public Task<OperationResult> RunAsync(string packageId, OperationKind kind, InstallOptions options,
        IProgress<OperationProgress>? progress = null, Action<string>? log = null, CancellationToken cancellationToken = default)
    {
        if (kind == OperationKind.Uninstall) _uninstalled.Add(packageId);
        else if (kind == OperationKind.Install) _uninstalled.Remove(packageId);
        return Task.FromResult(new OperationResult(OperationOutcome.Succeeded, 0));
    }

    public Task<Uri?> GetHomepageAsync(string packageId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Homepages.GetValueOrDefault(packageId));

    public Task<IReadOnlyList<string>> GetPinnedAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Pinned);

    public Task<OperationResult> SetPinnedAsync(string packageId, bool pinned, Action<string>? log = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new OperationResult(OperationOutcome.Succeeded, 0));

    public Task<int> RunCommandAsync(IReadOnlyList<string> arguments, Action<string> output, CancellationToken cancellationToken = default)
    {
        output("Found Git [Git.Git]");
        return Task.FromResult(0);
    }
}
