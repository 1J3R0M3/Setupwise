# Changelog

All notable changes to Setupwise are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.2.2] - 2026-12-21

The right-click menu runs options such as the installer wizard, no hash check or force right away, and the start
page uses the whole window.

### Added
- *Install with options* / *Update with options* in the right-click menu: with the installer wizard, only for you, for
  all users, without hash check, force, or without dependencies. Each runs right away for this one run.

### Changed
- The start page uses the whole width of a wide or maximized window; the profile cards fill the row.
- What Setupwise remembers for an app (who gets it, installation mode) is now in one submenu, *Remember for this app*.

## [1.2.1] - 2026-12-20

Setupwise is easier to use with a screen reader.

### Fixed
- Screen readers now read what things are called: every switch, choice, text box and icon button has a name, and the
  navigation, app and tweak lists no longer read internal class names.

## [1.2.0] - 2026-12-19

Setupwise can keep running in the background and tell you about new updates, the Microsoft Store version shows the
state of the Windows tweaks, and paid apps are marked.

### Added
- **Notifications and background** (R-24), all off until you turn them on: keep Setupwise running in the notification
  area when the window closes, start it hidden with Windows (installer/zip build), one quiet notification for updates
  you do not know yet (every 4 hours, daily or weekly), and a notification when installs finish while you do something
  else. A card after the intro – and once after updating – lets you choose; *Settings → Notifications and background*
  has the same switches.
- **Windows tweaks in the Microsoft Store version** (R-25): the page *Windows tweaks* shows the state of every tweak
  there too and opens the matching page in Windows Settings (`ms-settings:`), where you change the setting yourself.
  Tweaks that Windows Settings does not offer point to the full version, which still applies and undoes all tweaks
  with one click. The installer/zip build is unchanged.
- **Paid apps are marked** (R-26): catalog apps the vendor charges for show *Paid* or *Paid, free trial* next to their
  name, in every list.
- Starting Setupwise again while it runs brings the open window to the front (also for double-clicked `.setupwise`
  files) instead of opening a second one.

### Fixed
- Setupwise no longer crashes on start when *Light* or *Dark* is chosen under *Settings → Theme* ("You cannot unwatch
  a window that is not yet loaded"). Only *System* started.
- The tweak *Turn off location tracking* also sets the Windows policy *Turn off location*. On current Windows 11 its
  registry values alone did not always turn location off: *Settings → Privacy & security → Location* could still show
  location services on. Windows now locks those switches while the tweak is applied. A PC that had the old tweak
  applied shows it as not applied again until you apply it once more.

## [1.1.0] - 2026-12-09

Manage your installed apps (uninstall, reinstall, repair), an animated intro on the first start and a log that no
longer covers every page.

### Added
- **Manage installed apps** (R-21): right-click an installed app to *Reinstall* (`install --force`), *Uninstall and
  reinstall*, *Repair* (`winget repair`) or *Uninstall* (asks first). The *Installed* page gets a filter box and
  *Uninstall selected*. Every card can *Show details* (`winget show` in the console) and *Copy package id*.
- **Animated intro** on the very first start (R-23): the main features at a glance (tweaks only in the installer/zip build),
  then *Take the short tour* or *Get started*. Watch it again under *Settings → Advanced*. No animation when
  Windows animations are turned off.
- Catalog: **Moonfin**, a modern Jellyfin client, next to Jellyfin Media Player.

### Changed
- **The log folds away when you switch pages** (R-22): it shrinks into a slim bar at the bottom that shows the newest
  log line (and a spinner while something runs); one click opens it again, × hides it.

### Fixed
- Catalog: OpenCode uses its new winget id `Anomaly.OpenCode` (`SST.opencode` was removed from winget).

## [1.0.0] - 2026-10-31

Setupwise 1.0: the app catalog of WinUtil, Windows tweaks, ignored packages like UniGetUI and a new start page with a
welcome tour. A Microsoft Store version (app installer without the tweaks) follows separately.

### Added
- **Windows tweaks** (installer/zip build only): 19 tweaks from WinUtil for privacy, Explorer, taskbar and input –
  apply or undo with one click, state shown per tweak, optional restore point, one administrator prompt per run.
- **Ignored packages** like UniGetUI: ignore a package (all updates) or skip only one version; one page lists
  ignored packages, skipped versions and packages pinned in winget.
- Microsoft Store package (MSIX, `scripts/Build-Msix.ps1`, CI artifact `Setupwise-msix-ci-N`). The Store build has
  no own update check and no *Run as administrator*, opens `.setupwise` files via the package manifest, and opens the
  redirected log folder. See `docs/store.md`.
- Welcome tour on the first start (can be skipped, starts again from the start page or the settings).
- Context menu: *Install for* and *Installation mode* per app – kept for that app and shown on its card.
- *Try again* for apps that failed: with the installer wizard, `--force` or `--skip-dependencies`.
- *Update without hash check* in the context menu of an update (`--ignore-security-hash`, needs the option unlocked in winget).

### Changed
- App icons load much faster: the catalog brings the vendor homepage, so Setupwise no longer runs `winget show` for
  every app; more downloads run at once and the cache is read in the background.
- German texts reworked: clearer wording, „…“ quotes, "Programm" instead of a mix with "App", misleading texts fixed
  (e.g. "Keine Updates" for packages pinned in winget is now "In winget gesperrt").
- New start page: welcome banner, "How it works" in three steps, quick start with profiles.
- The one-off *Install with* submenu was replaced by the per-app options above.
- *Exclude from updates* (winget pin) is gone from the context menu: *Ignore package* does the same for you. Pins set
  earlier or with winget itself are shown under *Ignored packages* and can be lifted there.
- The catalog now uses the categories of [WinUtil](https://github.com/ChrisTitusTech/winutil) by Chris Titus Tech
  (Browsers, Communication, Development, Documents, Games, Microsoft tools, Multimedia, Pro tools, Self-hosted,
  Utilities) and includes its apps: 256 apps instead of 85, all with English and German descriptions. Credit in
  *Settings → About* and `THIRD-PARTY-NOTICES.md`.
- A few apps that change Windows itself or replace other vendors' clients are left out of the Store build
  (`"hideInStore"` in the catalog).

## [0.3.0] - 2026-10-31

### Added
- Page "Installed" with every app winget knows as installed.
- Right-click an app: *Install now* / *Update now*, and *Install with* one-off options (installer wizard,
  only for me, for all users, reinstall).
- Exclude an app from updates (blocking winget pin) or allow updates again, from the right-click menu.
- Skip one version of an update; newer versions are shown again. Skipped updates can be shown again in the settings.
- Console: run own winget commands from the bottom bar; the output appears in the log.
- Beta versions: the version shows its pre-release suffix, and the update check can offer betas (off by default).
- Four new categories (Graphics & photos, Security, Cloud storage, Runtimes) and 40 more apps.
- Clear status when an app could not be updated because it is still running.
- `docs/requirements.md`: requirements and roadmap.

### Changed
- Navigation: "Categories" and "My categories" are sections that can be folded in; the state is remembered.
- The navigation scrolls to the selected page.
- App names in the catalog can be translated (e.g. "Mozilla Firefox (Deutsch)").
- Polished German texts.

### Fixed
- After creating a category via "New category", the dialog opened a second time.

## [0.2.0] - 2026-09-30

### Added
- Own categories: create, rename and delete them; add apps via right-click on any app card;
  save the current selection as a category.
- Installation settings for winget: installation mode (silent, with progress, interactive),
  scope (user/machine), architecture, installer language, force, skip dependencies,
  show updates for unknown versions.
- Security checks (with warning): ignore checksum mismatches and skip the malware scan of
  archives, plus a button that allows these options in winget (admin).
- Clear status for "checksum mismatch" and "download failed", with a hint how to proceed.
- Privacy policy, shown during installation in English and German.

### Fixed
- The settings page was empty.
- Correct singular texts for one selected app or one update.
- Readable status labels in dark mode.

## [0.1.0] - 2026-09-30

First version of Setupwise as a Windows application (rewrite of the former PowerShell "Winget Installer").

### Added
- Windows 11 style app (WPF, Mica, light/dark mode) in English and German.
- Curated catalog with 35 apps in 7 categories and 5 profiles.
- Search in the full winget catalog.
- Updates page for installed apps with newer versions.
- Install queue with progress, cancel and log.
- Save and load selections as `.setupwise` files; double-click opens them in Setupwise.
- App icons from the vendor's website, cached locally (can be turned off).
- Check for new Setupwise versions on GitHub (can be turned off).
- Installer (per-user or all users) and portable zip.
