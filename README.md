<p align="center">
  <img src="assets/setupwise-256.png" width="112" alt="Setupwise logo">
</p>

<h1 align="center">Setupwise</h1>

<p align="center">
  <b>Set up a new Windows PC in minutes.</b><br>
  Pick your apps, click <i>Install</i>, grab a coffee.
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

A new PC usually means an afternoon of the same routine: open the browser, find the download page, dodge the fake
download buttons, click *Next* five times, untick the toolbar, repeat for the next app. Setupwise turns that into a
checklist. Tick what you want, click *Install*, and it installs one app after another while you do something else.

Under the hood it uses **winget**, the package manager that Microsoft builds into Windows. Every app comes from
the official winget source, which points to the vendor's own installer. Setupwise never downloads installers itself.

<!-- TODO: a few sentences in your own words: why you built Setupwise, who it is for (family PCs? fresh installs?),
     what annoyed you about the existing tools. This is the part that makes the page yours. -->

## Features

### Pick your apps in seconds

More than 250 well-known apps in 10 categories, each with a short description – browsers, communication,
documents, games, multimedia, developer and pro tools and more. Real app icons make it easy to find the right one.
Not in the list? Search the whole winget catalog with thousands of apps.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-category.png">
    <img src="docs/screenshots/en-light-category.png" width="760" alt="The Browsers category with app icons and descriptions">
  </picture>
</p>

### Start with a profile

*Essentials*, *Home office*, *Gaming PC*, *Creator* and *Developer*: one click ticks everything that belongs
together. Untick what you don't need, add what's missing.

### See everything before you install

*Your selection* lists every app you ticked. Right-click an app to choose who it is installed for (only you or
all users) and how (silently or with the installer's own wizard). Setupwise remembers that choice for the app.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-selection.png">
    <img src="docs/screenshots/en-light-selection.png" width="760" alt="Your selection with ten apps ready to install">
  </picture>
</p>

### Windows tweaks

Turn off telemetry and Bing results in the Start menu, show file extensions, move the taskbar icons to the left,
get *End task* in the taskbar and more – 19 tweaks based on [WinUtil](https://github.com/ChrisTitusTech/winutil).
Setupwise shows which ones are already active, can create a restore point first, and every tweak can be undone
with one click.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/en-dark-tweaks.png">
    <img src="docs/screenshots/en-light-tweaks.png" width="760" alt="Windows tweaks with their current state">
  </picture>
</p>

### And after the setup

- **Updates** – see which installed apps have a newer version and update them all at once.
- **Ignore packages** – skip a single version or ignore an app's updates for good.
- **Installed apps** – reinstall, repair or uninstall with a right-click.
- **Take your setup with you** – save your selection as a `.setupwise` file and open it on the next PC.
- **Own categories** – put together your own lists, e.g. "Mum's laptop" or "Work PC".
- **For power users** – installation options (scope, architecture, installer language), a console for your own
  winget commands and a detailed log.
- **Feels like Windows 11** – Mica, light and dark mode, English and German.

## Download and install

1. Download **`Setupwise-x.y.z-Setup-x64.exe`** from the [latest release](https://github.com/1J3R0M3/Setupwise/releases/latest).
2. Run it and follow the wizard. No admin rights needed.

Prefer no installer? The **portable zip** on the same page runs from any folder.

**Requirements:** Windows 10 (1809 or later) or Windows 11, x64, and *App Installer* from the Microsoft Store.
It is preinstalled on current Windows versions; if it is missing, Setupwise tells you where to get it.

> [!NOTE]
> Setupwise releases up to 1.1.0 are not code-signed, so Windows SmartScreen may warn you the first time.
> Choose *More info → Run anyway*. You can check the download against `SHA256SUMS.txt` on the release page.

### Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
What is signed, team roles and approval: [CODE_SIGNING.md](CODE_SIGNING.md). The application with SignPath Foundation
is in progress. Privacy: [PRIVACY.md](PRIVACY.md).

## FAQ

<details>
<summary><b>Where do the apps come from? Is that safe?</b></summary>

Setupwise runs `winget install --id <app> --exact` for every app you selected. winget downloads the installer from
the vendor's own address listed in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) and checks its
SHA-256 hash before running it. The catalog only contains well-known apps from the official vendors – no trial-ware,
no adware.
</details>

<details>
<summary><b>Do I need admin rights?</b></summary>

Not for Setupwise itself. Some apps need them to install; Windows then asks with its normal prompt. To avoid
several prompts in a row, start Setupwise as administrator (*Settings → Advanced*).
</details>

<details>
<summary><b>What does Setupwise send over the internet?</b></summary>

No telemetry, no account. Besides winget itself, Setupwise only loads app icons from the vendors' websites and checks
GitHub for a new Setupwise version. Both can be turned off. Details in the [privacy policy](PRIVACY.md).
</details>

<details>
<summary><b>How is this different from WinUtil or UniGetUI?</b></summary>

Both are great tools and Setupwise borrows ideas from them: the catalog categories and the tweaks come from
[WinUtil](https://github.com/ChrisTitusTech/winutil), ignoring packages works like in
[UniGetUI](https://github.com/Devolutions/UniGetUI). Setupwise aims to be simpler: one window, plain language,
sensible defaults, so you can hand it to someone who has never heard of a package manager.
</details>

<details>
<summary><b>Can I undo the Windows tweaks?</b></summary>

Yes. Every tweak has an *Undo*, and Setupwise can create a Windows restore point before applying them.
</details>

## Contributing

Contributions are very welcome – especially **new apps for the catalog** and **translations**. Neither needs any
C# knowledge. Found a bug or missing an app? [Open an issue](https://github.com/1J3R0M3/Setupwise/issues/new/choose).
See [CONTRIBUTING.md](CONTRIBUTING.md) for details and [SECURITY.md](SECURITY.md) for reporting security issues.

## License and credits

Setupwise is free software under the [GNU General Public License v3.0](LICENSE) or later.
The catalog categories and the Windows tweaks are based on [WinUtil](https://github.com/ChrisTitusTech/winutil) by
Chris Titus Tech (MIT license), see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Setupwise is not affiliated with Microsoft. The apps it installs are provided by their vendors under their own licenses.
