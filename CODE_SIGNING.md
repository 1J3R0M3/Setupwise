# Code signing policy

> **Status:** Setupwise releases are **not code-signed**. SignPath Foundation declined the application in
> December 2026 because the project does not have enough public visibility yet; it may apply again later. This policy
> is kept for that and describes how releases will be signed then. The Microsoft Store version is signed by Microsoft.

## What is signed

Once signing is set up: only files built from this repository's source code by the
[release workflow](.github/workflows/release.yml) on GitHub Actions:

- Setupwise's own program files: `Setupwise.exe`, `Setupwise.dll`, `Setupwise.Core.dll`
- the installer `Setupwise-<version>-Setup-x64.exe`

The portable zip contains the same signed program files. Third-party files shipped with Setupwise (the .NET runtime
and libraries) keep the signatures of their publishers. The uninstaller that Inno Setup creates during installation
(`unins000.exe`) is not signed. Every release is approved manually by an approver before it
is signed.

The Microsoft Store version is signed by Microsoft, not by SignPath.

## Team roles

| Role | Members |
|---|---|
| Committers and reviewers | [Members with write access to this repository](https://github.com/1J3R0M3/Setupwise/graphs/contributors) |
| Approvers | [@1J3R0M3](https://github.com/1J3R0M3) |

Changes from people without write access are reviewed before they are merged. All team members use multi-factor
authentication for GitHub and SignPath.

## Privacy

Setupwise has no telemetry and no account. Besides winget, it loads app icons from the vendors' websites and checks
GitHub for a new Setupwise version; both can be turned off in the settings. Apps are only searched for, installed or
updated when the user asks for it. See the [privacy policy](PRIVACY.md), which is also shown during installation.

## System changes and uninstalling

- Setupwise installs or updates apps only when the user starts it, and shows every app beforehand.
- Windows tweaks change registry values only after the user selects them and clicks *Apply*. The page explains that
  tweaks change Windows settings, offers to create a restore point first, and every tweak can be undone.
- Setupwise itself can be removed via *Windows Settings → Apps → Installed apps → Setupwise → Uninstall*. The
  portable version is removed by deleting its folder.
