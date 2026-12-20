# Contributing to Setupwise

Thanks for helping. Any kind of help is welcome: bug reports, ideas, apps for the catalog, translations and code.
This guide covers the most common contributions.

## About this project

Setupwise has one maintainer. Most of the code is written together with Claude Code, an AI coding assistant. The
maintainer decides what goes in, tests changes on Windows and is responsible for the result. The tests and CI checks
are there partly to catch the mistakes an AI makes.

What to expect:

- Setupwise is a spare-time project, so replies can take a few days. If nothing happens within a week, leave a
  comment.
- Small pull requests are reviewed faster than big ones. For a larger change, open an issue first so we can agree on
  the approach.
- On your first pull request, CI starts only after the maintainer approves the run. That is a GitHub default for new
  contributors.
- You may use AI tools too. Please read and test what you submit, and mention in the pull request that you used AI.

## 1. Add an app to the catalog

No C# needed: you only edit [`catalog/catalog.json`](catalog/catalog.json). If you would rather not open a pull
request, [suggest the app in an issue](https://github.com/1J3R0M3/Setupwise/issues/new?template=app_request.yml).

1. Find the winget id: `winget search <name>` and confirm with `winget show --id <Id> --exact`.
2. Add an entry to `apps`:
   ```jsonc
   { "id": "Vendor.App", "name": "App Name", "category": "utilities",
     "description": { "en": "What it does, in one short sentence.", "de": "Dasselbe auf Deutsch." } }
   ```
3. Optionally add the id to a profile under `profiles`.
4. Add `"hideInStore": true` if the app should not appear in the Microsoft Store build (tools that change Windows
   itself, or unofficial clients for other vendors' services).
5. Add `"cost": "trial"` for a paid app with a free trial, or `"cost": "paid"` for one without. Leave it out if a free
   version is enough for private use.

**What belongs in the catalog?** An app fits when:

- it is in the official winget source, published by its own vendor,
- many people would want it on a new PC, or it is a well-known tool in its field,
- its installer does not add anything you did not ask for (no adware, no bundled extras).

Paid apps are welcome too, also ones that only offer a trial. Setupwise marks them as paid, so nobody is surprised
later. Suggestions from an app's own developer are welcome and are judged the same way. Apps that are not in the
catalog can still be installed through the search in Setupwise.

The categories and their apps follow [WinUtil](https://github.com/ChrisTitusTech/winutil) by Chris Titus Tech (MIT,
see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)), plus power-user tools in *Pro tools*, *Microsoft tools* and
*Self-hosted*. If WinUtil lists an app in another category, use the same category.

CI checks automatically that the JSON is valid, every category and profile reference exists, and the id exists in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs).
The same id check also runs every week. If an id disappears (vendors rename packages now and then), it opens an issue
labelled `good first issue`.

## 2. Translate Setupwise

UI texts live in [`src/Setupwise.App/Localization/Strings`](src/Setupwise.App/Localization/Strings):

1. Copy `en.json` to `<language code>.json` (for example `fr.json`) and translate the values. Keep placeholders like `{0}` exactly as they are.
2. Add the language to `Loc.Available` in [`Loc.cs`](src/Setupwise.App/Localization/Loc.cs).
3. Add translations to the texts in `catalog/catalog.json` (`"fr": "..."`).

Missing keys fall back to English; tests check that every key and placeholder matches.

## 3. Code

### Build and test

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The app runs on Windows, but everything **builds and tests on Linux and macOS** too:

```bash
dotnet build Setupwise.slnx
dotnet test --solution Setupwise.slnx
dotnet run --project src/Setupwise.App      # Windows only
```

Release files (installer needs [Inno Setup](https://jrsoftware.org/isinfo.php) on Windows):

```powershell
./scripts/Build-Release.ps1                 # artifacts/dist
./scripts/Build-Release.ps1 -SkipInstaller  # only the portable zip
```

### Project layout

| Path | Contents |
|---|---|
| `src/Setupwise.Core` | Platform-independent logic: catalog, winget integration, icon lookup, selection files, update check. Fully unit-tested. |
| `src/Setupwise.App` | WPF app (MVVM with CommunityToolkit.Mvvm, UI with [WPF-UI](https://github.com/lepoco/wpfui)). |
| `tests/Setupwise.Core.Tests` | xUnit tests, including checks of the catalog and all translations. |
| `catalog/catalog.json` | The curated app catalog and profiles. |
| `installer/Setupwise.iss` | Inno Setup script. |
| `legacy/` | The original PowerShell version (no longer developed). |

### Two versions, one codebase

There is one branch and one codebase for both versions. A build property decides which one you get:

| Version | Build | Script |
|---|---|---|
| Full (installer and zip) | default | `scripts/Build-Release.ps1` |
| Microsoft Store (MSIX) | `-p:SetupwiseFlavor=Store` | `scripts/Build-Msix.ps1` |

To see the Store version on your PC: `dotnet run --project src/Setupwise.App -p:SetupwiseFlavor=Store`.
What differs is decided in one place, `AppFeatures` in
[`src/Setupwise.Core/Distribution`](src/Setupwise.Core/Distribution). Please add a switch there instead of checking the
version elsewhere in the code. Background and limits of the Store version: [docs/store.md](docs/store.md).

### Your pull request

1. Fork the repository and create a branch, for example `fix/search-crash`.
2. Make the change, run `dotnet build Setupwise.slnx` and the tests.
3. Open a pull request and say what you changed and how you tested it.
4. CI builds and tests everything and attaches a test installer (`Setupwise-ci-N`). The maintainer tries it on
   Windows before merging.

### Guidelines

- Warnings are errors; keep the build clean.
- Logic goes into `Setupwise.Core` with tests; the app stays thin.
- Code and comments in English; every UI text goes through `Loc` (no hard-coded strings in XAML).
- UI texts are plain and short: say what happens, no slogans, no dashes as sentence connectors.
- Keep pull requests focused and describe what you tested.

## Maintainers

- The maintainer's own code changes go through a branch (`feature/<topic>`, `fix/<topic>`) and a pull request, like
  everyone else's. Docs and typo fixes may go directly to `main`.

## Releases (maintainers)

1. Update `VersionPrefix` in `Directory.Build.props` and the `CHANGELOG.md`, commit to `main`.
2. `git tag -a v<version> -m "Setupwise <version>" && git push origin v<version>` (betas: `v<version>-beta.N`).
3. The *Release* workflow builds, tests and publishes installer, portable zip and checksums.
   With code signing set up, it waits twice for your approval in SignPath (program files, then the installer;
   up to two hours each; after a timeout, re-run the job).
4. Fixes for an older release go to a `release/X.Y.x` branch created from its tag.

### Code signing (SignPath)

Not set up: SignPath Foundation declined the application in December 2026 (see [CODE_SIGNING.md](CODE_SIGNING.md)),
so the signing steps are skipped and releases are unsigned. They are kept for a later application. The release
workflow signs only when the repository has:

| Name | Kind | Value |
|---|---|---|
| `SIGNPATH_ORGANIZATION_ID` | variable | organization id from SignPath |
| `SIGNPATH_API_TOKEN` | secret | API token of a SignPath user with submitter rights for the project |
| `SIGNPATH_PROJECT_SLUG` | variable, optional | project slug, default `Setupwise` |
| `SIGNPATH_SIGNING_POLICY_SLUG` | variable, optional | signing policy slug, default `release-signing` |

In SignPath, the project needs the trusted build system *GitHub.com* and two artifact configurations with the slugs
`app` and `installer`; their content is kept in [`.signpath/artifact-configurations`](.signpath/artifact-configurations)
(SignPath does not read it from the repository, so paste changes there).
