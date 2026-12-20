<p align="center">
  <img src="assets/setupwise-256.png" width="112" alt="Setupwise logo">
</p>

<h1 align="center">Setupwise</h1>

<p align="center">
  <b>Set up a new Windows PC in minutes.</b><br>
  Tick the apps you want, click <i>Install</i> and let it run.
</p>

<p align="center">
  <a href="https://github.com/1J3R0M3/Setupwise/releases/latest"><img src="https://img.shields.io/github/v/release/1J3R0M3/Setupwise?include_prereleases&label=download&color=0067c0" alt="Latest release"></a>
  <a href="https://github.com/1J3R0M3/Setupwise/releases"><img src="https://img.shields.io/github/downloads/1J3R0M3/Setupwise/total?color=0067c0" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0067c0" alt="Windows 10 and 11">
  <a href="https://github.com/1J3R0M3/Setupwise/actions/workflows/ci.yml"><img src="https://github.com/1J3R0M3/Setupwise/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPLv3-blue" alt="License: GPL v3"></a>
</p>

<p align="center">
  <a href="https://github.com/1J3R0M3/Setupwise/releases/latest"><b>Download</b></a> ·
  <a href="https://apps.microsoft.com/detail/9NX4ZQZ31PSJ"><b>Microsoft Store</b></a> ·
  <a href="#features">Features</a> ·
  <a href="#faq">FAQ</a> ·
  <a href="README.de.md">Deutsch</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-start.png">
    <img src="docs/screenshots/en-light-start.png" width="860" alt="Setupwise start page with the profiles Essentials and Home office selected">
  </picture>
</p>

---

A new PC usually means a whole afternoon of the same routine. Open the browser, find the download page, avoid the
fake download buttons, click *Next* five times, untick the toolbar. Then the next app. Setupwise turns that into a
checklist. You tick what you want, click *Install*, and it installs one app after another while you do something else.

Under the hood it uses winget, the package manager Microsoft ships with Windows. Every app comes from the official
winget source, which points to the vendor's own installer. Setupwise itself doesn't download any installers.

<!-- [FEHLT: a few sentences in my own words on why I built Setupwise and who it is for] -->

## Features

### Pick your apps

Over 250 well-known apps in 10 categories, each with a short description. Browsers, communication, documents,
games, multimedia, developer and pro tools and more. The real app icons help you find the right one quickly.
If an app isn't in the list, you can search the whole winget catalog with thousands of apps.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-category.png">
    <img src="docs/screenshots/en-light-category.png" width="760" alt="The Browsers category with app icons and descriptions">
  </picture>
</p>

### Start with a profile

There are five profiles: *Essentials*, *Home office*, *Gaming PC*, *Creator* and *Developer*. One click ticks all
the apps that belong to a profile. Then you untick what you don't need and add what's missing.

### See everything before you install

*Your selection* lists every app you ticked. Right-click an app to choose who gets it (only you or all users) and
how it installs (silently or with the installer's own wizard). Setupwise remembers that for the app.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-selection.png">
    <img src="docs/screenshots/en-light-selection.png" width="760" alt="Your selection with ten apps ready to install">
  </picture>
</p>

### Windows tweaks

There are 19 tweaks based on [WinUtil](https://github.com/ChrisTitusTech/winutil). For example turning off telemetry
and Bing results in the Start menu, showing file extensions, moving the taskbar icons to the left or adding
*End task* to the taskbar. Setupwise shows which ones are already active and can create a restore point first.
Every tweak can be undone with one click. The [Microsoft Store version](#download-and-install) only shows their state.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-tweaks.png">
    <img src="docs/screenshots/en-light-tweaks.png" width="760" alt="Windows tweaks with their current state">
  </picture>
</p>

### After the setup

- Updates: see which installed apps have a newer version and update all of them at once.
- Ignore packages: skip a single version or ignore an app's updates for good.
- Installed apps: reinstall, repair or uninstall with a right-click.
- Take your setup with you: save your selection as a `.setupwise` file and open it on the next PC.
- Own categories: make your own lists, e.g. "Mum's laptop" or "Work PC".
- For power users there are installation options (scope, architecture, installer language), a console for your own
  winget commands and a detailed log.
- It looks like Windows 11, with Mica and light and dark mode. The app is in English and German.

## Download and install

Setupwise comes in two versions. Both are built from the code in this repository and install apps the same way. The
Store version has fewer features, because Store apps are limited in changing Windows settings and in running as
administrator.

| | Full version (installer or zip) | Microsoft Store version |
|---|---|---|
| Get it from | [GitHub releases](https://github.com/1J3R0M3/Setupwise/releases/latest) | [Microsoft Store](https://apps.microsoft.com/detail/9NX4ZQZ31PSJ) |
| Pick, install and update apps | yes | yes, with a few apps fewer in the catalog |
| Windows tweaks | apply and undo | shows their state and opens the matching page in Windows Settings |
| Start Setupwise as administrator | yes | no, installers still ask when they need it |
| Start with Windows | yes, off by default | no |
| Updates of Setupwise | tells you about new versions | installed by the Store |
| Signed | not yet | yes, by Microsoft |

### Full version

1. Download `Setupwise-x.y.z-Setup-x64.exe` from the [latest release](https://github.com/1J3R0M3/Setupwise/releases/latest).
2. Run it and follow the wizard. You don't need admin rights.

If you'd rather not install anything, there's also a portable zip on the same page. It runs from any folder.

### Microsoft Store version

Open [Setupwise in the Microsoft Store](https://apps.microsoft.com/detail/9NX4ZQZ31PSJ) and click *Install*.

### Requirements

You need Windows 10 (1809 or later) or Windows 11 on x64, and *App Installer* from the Microsoft Store. It comes
preinstalled on current Windows versions. If it's missing, Setupwise tells you where to get it.

> [!NOTE]
> The full version isn't code-signed yet, so Windows SmartScreen may show a warning the first time you run
> Setupwise. Click *More info* and then *Run anyway*. If you want to check the download, compare it with
> `SHA256SUMS.txt` on the release page.

### Code signing policy

Releases on GitHub aren't signed yet: SignPath Foundation declined our application for now, because Setupwise is still too
little known. What will be signed, who does what and how releases are approved is in [CODE_SIGNING.md](CODE_SIGNING.md).
The privacy policy is in [PRIVACY.md](PRIVACY.md).

## FAQ

<details>
<summary><b>Where do the apps come from? Is that safe?</b></summary>

For every app you selected, Setupwise runs `winget install --id <app> --exact`. winget downloads the installer from
the vendor's own address listed in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) and checks its
SHA-256 hash before running it. The catalog only has well-known apps from the official vendors. No trialware, no
adware.
</details>

<details>
<summary><b>Do I need admin rights?</b></summary>

Not for Setupwise itself. Some apps need them to install, and Windows then asks with its usual prompt. If you don't
want several prompts in a row, start Setupwise as administrator (*Settings → Advanced*, full version only).
</details>

<details>
<summary><b>What does Setupwise send over the internet?</b></summary>

No telemetry, no account. Apart from winget, Setupwise only loads app icons from the vendors' websites and checks
GitHub for a new version of Setupwise. You can turn both off. The details are in the [privacy policy](PRIVACY.md).
</details>

<details>
<summary><b>How is this different from WinUtil or UniGetUI?</b></summary>

Both are good tools and Setupwise borrows from them. The catalog categories and the tweaks come from
[WinUtil](https://github.com/ChrisTitusTech/winutil), and ignoring packages works like in
[UniGetUI](https://github.com/Devolutions/UniGetUI). The difference is that Setupwise tries to stay simple. One
window, plain language and sensible defaults, so you can hand it to someone who has never heard of a package manager.
</details>

<details>
<summary><b>Can I undo the Windows tweaks?</b></summary>

Yes. Every tweak has an *Undo*, and Setupwise can create a Windows restore point before applying them.
</details>

## Contributing

Setupwise is made by one person, with a lot of help from an AI coding assistant (Claude Code). It's a spare-time
project, so replies can take a few days.

Any help is welcome:

- Report a bug or something that is unclear: [open an issue](https://github.com/1J3R0M3/Setupwise/issues/new/choose).
- Suggest an app for the catalog, or add it yourself. You only edit one JSON file.
- Translate Setupwise into your language. You don't need to know C#.
- Fix a bug or build a feature. Issues labelled
  [good first issue](https://github.com/1J3R0M3/Setupwise/labels/good%20first%20issue) are a good start.

How it works is in [CONTRIBUTING.md](CONTRIBUTING.md). Please report security issues as described in
[SECURITY.md](SECURITY.md).

## License and credits

Setupwise is free software under the [GNU General Public License v3.0](LICENSE) or later.
The catalog categories and the Windows tweaks are based on [WinUtil](https://github.com/ChrisTitusTech/winutil) by
Chris Titus Tech (MIT license), see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Setupwise is not affiliated with Microsoft. The apps it installs are provided by their vendors under their own licenses.
