# Microsoft Store package (R-13)

Setupwise is also built as an **MSIX package** for the Microsoft Store. This page describes how the Store build
differs, how to build and test it, what was verified in Microsoft's documentation, and what the maintainer has to do
in Partner Center. Requirement: [R-13](requirements.md#r-13-microsoft-store-package).

All facts below were checked on learn.microsoft.com on 2026-10-31 (links in [Sources](#sources)). Things the
documentation does not answer are marked **not documented – test on Windows**.

## What is different in the Store build

The Store build is the normal app published with `-p:SetupwiseFlavor=Store`. The flavour is stored as assembly
metadata and read by `AppPaths.Flavor`; `AppFeatures` (in `Setupwise.Core/Distribution`) decides what is on.

| | Installer / zip (Standard) | Store (MSIX) |
|---|---|---|
| Own update check (GitHub Releases API) | yes, can be turned off | **off**, the setting is hidden – the Store updates the app |
| Auto-updater (R-14, not built yet) | planned | **off** (`AppFeatures.AutoUpdate`) |
| *Restart as administrator* | yes | **hidden**, see [Elevation](#run-as-administrator-runas) |
| *Unlock security options* (elevated `winget settings --enable`) | yes | **hidden**, same reason; installers that need admin rights still show their own UAC prompt |
| Windows tweaks (R-19, R-25) | page *Windows tweaks*: apply, undo, restore point | **state only** (`AppFeatures.TweaksApply` off): each tweak opens its Windows Settings page (`settingsUri` in `tweaks.json`), tweaks without one say "one click in the full version"; a hint at the top names the full version, **without a link** (policy 10.1.5, see [Windows tweaks in the Store](#windows-tweaks-in-the-store-r-25-research)). No tour step, no intro card |
| App catalog | all apps | without apps marked `"hideInStore": true` in `catalog.json` (tools that change Windows itself or replace other vendors' clients, e.g. MSEdgeRedirect, OFGB); `AppCatalog.For(flavor)` |
| `.setupwise` file association | registry, by Inno Setup | package manifest (`uap3:FileTypeAssociation`) |
| Settings, categories, logs, icon cache | `%APPDATA%` / `%LOCALAPPDATA%` | same paths, but redirected by Windows, see [AppData](#appdata-redirection) |
| *Open log folder* | opens the folder | opens the redirection target, because File Explorer does not see redirected files |
| Signing | unsigned, SignPath Foundation declined for now (R-15) | the Store signs the package |
| Version in *Settings → About* | `0.3.0` | `0.3.0 (Microsoft Store)` |

## Build and test

```powershell
pwsh ./scripts/Build-Msix.ps1                    # artifacts/msix/Setupwise-<version>-x64.msix + layout/
pwsh ./scripts/New-MsixAssets.ps1                # only when the app icon changed: regenerates the logos
```

`Build-Msix.ps1` needs Windows with the Windows SDK (`MakeAppx.exe`, `MakePri.exe`). It publishes the Store flavour
self-contained for x64, fills in `installer/msix/AppxManifest.xml` (identity from `installer/msix/identity.json`),
indexes the logos into `resources.pri` and packs everything with `MakeAppx.exe pack`.

**CI:** the `msix` job in `ci.yml` uploads the artifact `Setupwise-msix-ci-N` (the `.msix` and the unpacked
`layout/` folder); the UI test also runs against the Store build and uploads `screenshots-store-N`. `release.yml`
builds the MSIX for every tag as workflow artifact `Setupwise-msix-vX.Y.Z` – it is **not** attached to the GitHub
release, because an MSIX that is not signed cannot be installed by users anyway.

**Test on Windows (without signing):** with *Developer Mode* on (Settings → System → For developers), register the
unpacked folder from the CI artifact:

```powershell
Add-AppxPackage -Register .\layout\AppxManifest.xml   # installs "Setupwise" into the Start menu
Get-AppxPackage 1J3R0M3.Setupwise | Remove-AppxPackage # uninstall again
```

Put `layout` in a folder with a **short path** (e.g. `C:\Temp\swmsix`): from a deep folder the registration failed
with `0x80073CF0` / `0x80070003` ("path not found"). The package runs from that folder, so keep it until the package
is removed again.

`-Register` "registers an application in development mode … from a folder of unpackaged files". The `.msix` itself
can only be installed after signing; the Store does that. Before a submission, run the **Windows App Certification
Kit** on the `.msix` (Microsoft recommends it to find manifest and image problems).

### Why MakeAppx and not a packaging project

- *Single-project MSIX* only supports WinUI 3 apps (Windows App SDK) – Setupwise is WPF.
- The *Windows Application Packaging Project* (`.wapproj`) needs Visual Studio's MSIX tooling; added to
  `Setupwise.slnx` it would break `dotnet build` on Linux (CI and development).
- Packaging "manually" with a hand-written manifest and `MakeAppx.exe` is a documented way for Win32/WPF apps and
  only needs the Windows SDK, which the `windows-latest` runner has.

`MakeAppx.exe` cannot create `.msixupload` files; Partner Center accepts `.msix` too (without symbols, so no crash
analytics in Partner Center).

## Findings

### Run as administrator (`runas`)

- Microsoft's packaging checklist: *"apps that require elevation for any part of their functionality won't be
  accepted into the Store."*
- `allowElevation` is a **restricted capability** for apps that *"depend on auto-elevation, either at launch or
  during runtime"*. For Store submissions it *"is subject to approval under strict criteria"*; Microsoft asks to
  contact `reportapp@microsoft.com` in advance with a justification.
- Whether a user-started `ShellExecute` with verb `runas` on the packaged `Setupwise.exe` works **without**
  `allowElevation` is **not documented – test on Windows**. Only community answers exist, and they contradict each
  other.

**Decision in the Store build:** Setupwise runs as the normal user (`asInvoker`, as before) and offers no elevation of
its own. `allowElevation` is not declared. Installs still work: winget starts each installer, and installers that need
admin rights show their own UAC prompt – that is the normal behaviour of the Standard build when it is not elevated.
If a Windows test shows that `runas` works from the package and the Store accepts it, switching
`AppFeatures.SelfElevation` back on is a one-line change.

### AppData redirection

For packaged desktop apps on Windows 10 1903 and later (documented in *Understanding how packaged desktop apps run on
Windows*):

- **New** files and folders under `AppData\Local` and `AppData\Roaming` are written to a private per-user,
  per-package location and merged back into the real path – for the app itself.
- When the app opens a file, Windows first looks in the private location, then in the real `AppData`. A file opened
  from the real location is **not** virtualized: changes go to the real file.
- On uninstall, the redirected files are removed.

What this means for Setupwise (`%APPDATA%\Setupwise\settings.json`, `categories.json`,
`%LOCALAPPDATA%\Setupwise\{Logs,IconCache}`):

| Situation | Result |
|---|---|
| Only the Store version was ever used | Settings live in the private location and are removed on uninstall. A later installer version starts with defaults. |
| The installer version ran before | The Store version finds the existing `settings.json` / `categories.json` in the real folder and changes them there – both versions share these two files. New files (new log days, new icons) are private. |
| User opens the log folder | File Explorer runs outside the package and only sees the real folder. Setupwise therefore asks Windows for the redirection target (`SHGetKnownFolderPath` with `KF_FLAG_RETURN_FILTER_REDIRECTION_TARGET`, documented for exactly this) and opens that folder if it exists. |

The capability `unvirtualizedResources` could turn redirection off, but Microsoft says it is meant for certain games
and packages with external location and *"is not intended to be used for other scenarios"* – not used.

**Test on Windows:** where `settings.json` really lands on a fresh install, and that *Open log folder* shows today's
log.

### File association

`installer/msix/AppxManifest.xml` declares `uap3:FileTypeAssociation Name="setupwise"` for `.setupwise` with
`Parameters="&quot;%1&quot;"`; Setupwise reads the path from the command line as before. Microsoft's docs ask to quote
`%1` because paths may contain spaces. The name must be lower case. The installer's ProgID `Setupwise.Selection` is not
migrated (`rescap3:MigrationProgIds` would allow that; left out to keep the manifest small).
**Test on Windows:** double-click on a `.setupwise` file opens it in the Store version.

### Package version

The Store requires `Major.Minor.Build.0`: the fourth number is reserved for the Store, and **the first number must
not be 0**. So `0.x` versions can be built and tested, but **not submitted** – the first Store submission has to be
**1.0.0** or later. `Build-Msix.ps1` warns about this. R-17 plans 1.0 "when the Store package is live"; in practice
1.0.0 is the version that goes to the Store (see the checklist).

### Store policies that matter for Setupwise (version 7.20)

- **10.2.3** – a product *"must not offer to install secondary software that is not developed by you and does not
  enhance the functionality of your product"*. Installing apps the user picks is Setupwise's core function, not
  bundled software – say so in the certification notes.
- **10.2.4** – a dependency on other software must be disclosed *"at the beginning of the description"*: Setupwise
  needs **winget (App Installer)**.
- **10.2.2** – no downloading and running of code that changes the described functionality. Setupwise only runs
  winget with the user's choices.
- **10.5.1** – a privacy policy is required if the product accesses, collects or transmits personal information.
  Setupwise's icon and winget requests transmit the user's IP address, so provide `PRIVACY.md` as privacy policy URL.
- **11.11** – an age rating via the IARC questionnaire is required.
- **10.2.9** (EXE/MSI submission instead of MSIX) requires an installer signed with a CA certificate – not possible
  without code signing (R-15), so MSIX is the only way for Setupwise.

### Windows tweaks in the Store (R-25 research)

Checked on 2026-12-19 (sources under [Sources](#sources), Store Policies 7.20). Question: can the 19 tweaks of
`catalog/tweaks.json` (R-19) be offered in the Store build, ideally all of them?

**The tweaks by hive** (checked in `tweaks.json`): 10 only HKCU (`bing-search`, `dark-mode`, `file-extensions`,
`hidden-files`, `taskbar-left`, `taskbar-search`, `task-view`, `end-task`, `sticky-keys`, `mouse-acceleration`),
2 mixed (`telemetry`: HKCU + HKLM; `numlock`: HKCU + `HKU\.Default`), 7 only HKLM (`activity-history`, `location`,
`consumer-features`, `device-companion-apps`, `long-paths`, `detailed-bsod`, `verbose-logon`). HKLM and HKU need
administrator rights.

#### How other apps do it

Checked with `winget show --source msstore` (installer type and URL as the Store reports them):

| App (Store id) | Store package | Notes |
|---|---|---|
| UniGetUI (`XPFFTQ032PTPHF`) | **EXE** (Win32 submission), installer on Devolutions' CDN | The normal Inno Setup installer, run with `/MSStore` ("skip the MSVC and WebView2 dependency installers, do not launch UniGetUI after installation, and disable startup at login", `docs/CLI.md`). Signed during the build with Devolutions' own certificate from Azure Key Vault (`SignTool=azsign`, `build-release.yml`). No MSIX manifest in the repository, so no `allowElevation` – the app runs unpackaged and elevates like the GitHub version. |
| Microsoft PowerToys (`XP89DCGQ3K6VLD`) | **EXE**, installer URL on `github.com/microsoft/PowerToys/releases` | Shows that a versioned GitHub release URL is accepted as download URL. |
| Ashampoo WinOptimizer 2025 (`XPFPBXFGL2G7CK`), Nova Tweaks (`XPFD520T73KFV6`) | **EXE** | System "optimizer"/tweak apps are in the Store – as Win32 submissions. |
| PC Tweaker (`9NH3C6DT1G87`) | MSIX (`msstore`) | What it can change from inside the package is unknown. |

Every app found that changes Windows or needs admin rights is a **Win32 (EXE) submission**, not an MSIX.

#### Way 1: Win32 submission (EXE/MSI) instead of MSIX

- Policy **10.2.9**: non-gaming products may submit an HTTPS download URL; the installer must be `.msi` or `.exe`;
  *"The binary and all of its Portable Executable (PE) files must be digitally signed with a code signing certificate
  that chains up to a certificate issued by a Certificate Authority (CA) that is part of the Microsoft Trusted Root
  Program"*; versioned URL, binary must not change; silent install, *"however a User Account Control (UAC) dialog is
  allowed"*; standalone installer, no web stub. OV/EV and hash algorithm are not specified. The docs do not say that
  the Store signs EXE/MSI – the Store signs only MSIX (*"Free Microsoft code signing and CDN hosting"* is listed for
  MSIX). Win32 submissions are allowed since June 2021.
- The app then runs **unpackaged**: no AppData/registry virtualization, elevation as today, all 19 tweaks, also
  autostart (R-24) and *Restart as administrator*. The MSIX rules about elevation (*"apps that require elevation for
  any part of their functionality won't be accepted"*) are in the MSIX packaging docs; the Win32 rules only mention
  the UAC dialog.
- The Store copy must not update itself from GitHub: the docs do not say so for Win32 apps, but every update needs a
  new versioned URL in Partner Center. Like UniGetUI's `/MSStore`, the installer would need a switch that turns off
  the own update check (today the Store flavour is a build-time setting).
- **Certificate for a private person in Germany** (compared with R-15):
  - SignPath Foundation: declined in December 2026, reapplying later is welcome. Whether a certificate in
    SignPath Foundation's name is accepted for a submission under the `1J3R0M3` account: **not documented – ask
    Partner Center support**.
  - Azure Artifact Signing: *"Individual developers must be located in the United States or Canada"* (quickstart,
    May 2026) – still not available.
  - Certum Open Source Code Signing: €69 for the set with card and reader (shop, 2026-12-19), only for individuals with
    a public open-source project, the certificate holds the person's data with the prefix "Open Source Developer"
    (so the **real name** is public), revoked if used for commercially distributed software. Whether Certum is in the
    Trusted Root Program was not confirmed from Microsoft's list (only Certum's own claim).
  - So: free and without real name there is no accepted certificate today.
- **SmartScreen for GitHub downloads:** a Store-signed MSIX does **not** help – *"Store-distributed apps are signed by
  a Microsoft certificate"*, nothing says that this carries over to a separate EXE. A Win32 submission is different:
  the Store installs exactly the signed installer from GitHub, so the signature that the Store requires is the same
  that helps GitHub downloads (reputation still builds over time; *"EV certificates no longer bypass SmartScreen"*).
  Way 1 therefore means: solve R-15 first.

#### Way 2: MSIX with `allowElevation`

The capability docs describe `allowElevation` for apps *"developed by Microsoft partners or enterprise organizations"*
that depend on auto-elevation; for the Store it is *"subject to approval under strict criteria"* (see
[Run as administrator](#run-as-administrator-runas)). For an individual developer without a partner status an
approval is unlikely, and it would not solve HKCU virtualization (below). Not realistic.

#### Way 3: MSIX with unvirtualized registry

- `desktop6:RegistryWriteVirtualization="disabled"` (Windows 10 1903, build 18362): *"If disabled, other apps can read
  or write the same registry entries."* Needs `unvirtualizedResources`, *"currently intended to be used only by certain
  types of desktop PC games that are published by Microsoft and our partners"*.
- **Flexible virtualization** (`virtualization:RegistryWriteVirtualization` with `virtualization:ExcludedKeys`,
  up to 1000 keys): only the listed keys are written to the real registry and stay after uninstall. *"You can declare
  only Registry locations that are within HKCU."* The element *"requires the unvirtualizedResources restricted
  capability"*. Minimum version: the overview says *"introduced in Windows 11"*, the element page says build 20348 –
  the docs disagree.
- At best this covers the 10 HKCU tweaks (no HKLM, no elevation), and only with a restricted capability that Microsoft
  describes for games. Not realistic for the Store.

#### Way 4: a process outside the package

- Registry rules for packaged apps: *"All writes under HKCU are copied on write to a private per-user, per-app
  location"* – but the section *"applies only to virtualized apps"*, and the page does not say which packaged apps are
  virtualized. The *Prepare* page says HKLM writes fail with access denied, *Behind the scenes* says writes outside the
  package are *"allowed as long as the user has permission"*. **Contradictory – test on Windows.**
- Child processes: `PROC_THREAD_ATTRIBUTE_DESKTOP_APP_POLICY` (Windows 10 1703+) lets a packaged app choose whether
  child processes run *"outside of the desktop app runtime environment"*;
  `PROCESS_CREATION_DESKTOP_APP_BREAKAWAY_ENABLE_PROCESS_TREE` is documented as *"the default for processes for which
  no policy has been set"*. Whether such a child (e.g. the tweak engine's `powershell.exe`) writes to the real HKCU:
  **not documented – test on Windows**. The *Prepare* page also advises: *"Avoid starting command utilities such as
  PowerShell and Cmd.exe."*
- `uap10:RuntimeBehavior="win32App"` + `uap10:TrustLevel="mediumIL"` (Windows 10 2004) is meant for *"other kinds of
  Win32 app, including apps packaged with external location"*; the docs do not tie it to switching off virtualization.
- Elevated child processes (`runas`) from the package: **not documented – test on Windows** (see above). Without
  elevation, HKLM tweaks are impossible anyway.
- Store: policy **10.6** – *"You must not circumvent operating system checks for capability usage."* Using a documented
  API is not circumventing, but a reviewer may see it that way. Medium risk, and HKCU only.

**HKCU test, 2026-12-19** (Windows 11 build 26300, CI build `1.1.0-ci.58` from the never-merged branch
`feature/r25-store-hkcu-test`, layout registered with `Add-AppxPackage -Register`, log: `Store, packaged: True`,
`admin: False`; tweak `file-extensions`, `HideFileExt` before: `1`):

| Path | Setupwise shows | `reg query` outside the package | File Explorer |
|---|---|---|---|
| A: normal *Apply* (child `powershell.exe`, no elevation, no desktop app policy set) | applied, *Active* | `0x0` | shows `.txt` |
| A: *Undo* | undone, *Not active* | `0x1` | – |
| B: write from the app process (`Registry.CurrentUser`) | *Active*, read back `0` | still `0x1` | no extensions |
| B: undo in the app process | *Not active*, read back `1` | `0x1` | – |

- A child process started without a desktop app policy wrote to the **real** HKCU – consistent with
  `BREAKAWAY_ENABLE_PROCESS_TREE` being the default. B: the app's own writes are **virtualized** (private hive under
  `%LOCALAPPDATA%\Packages\<PackageFamilyName>\SystemAppData\Helium`), the app reads its own copy back, Windows and
  Explorer never see it.
- So Way 4 works technically for the 10 HKCU tweaks, but only through a `powershell.exe` child (which the *Prepare*
  page advises against) and only as observed on one PC with a sideloaded layout. Whether a Store-installed, signed
  package behaves the same: **not documented – test on Windows**. The review risk (10.2.8, 10.6) is unchanged.
- For Tweaks light the state shown is right as long as the package never writes the value itself (it only reads, and
  reads fall through to the real registry). After B the private hive holds a copy of `HideFileExt`; removing the
  test package (`Remove-AppxPackage`) deletes it.
- Side finding: the log files of this run (`setupwise-2026-12-19.log`, `tweaks-*.log`) were created in the **real**
  `%LOCALAPPDATA%\Setupwise\Logs`, which already existed from the installer version – not in the package's
  `LocalCache` as described under [AppData redirection](#appdata-redirection) for new files. Cause not documented.
- **Decided (2026-12-19):** the first Store submission stays with Tweaks light; the HKCU path is tested again with a
  private Store package once Setupwise is in the Store (R-25 *Later*).

#### Way 5: "Tweaks light"

The page shows the tweaks and their state, and opens the matching Windows Settings page via an `ms-settings:` URI; the
user changes the setting there. Launching Settings is the documented, supported way (*Launch Windows Settings*). A
first look at the official URI list: `ms-settings:colors`, `taskbar`, `privacy-general`, `privacy-feedback`,
`privacy-activityhistory`, `privacy-location`, `developers`, `easeofaccess-keyboard`, `mousetouchpad`,
`search-permissions` exist; each tweak's page (and Windows 10/11 differences) still has to be checked one by one.
Built as **R-25** (chosen 2026-12-19). The links in `catalog/tweaks.json`:

| Tweak | `settingsUri` | Page in Microsoft's list | Note | Windows 11 build 26300 (2026-12-19) |
|---|---|---|---|---|
| `telemetry` | `ms-settings:privacy-feedback` | Privacy → Feedback & diagnostics | diagnostic data and tailored experiences; the advertising ID is on `privacy-general` | ✅ *Diagnostics & feedback* |
| `location` | `ms-settings:privacy-location` | Privacy → Location | | ✅ page; but see the note below the table |
| `dark-mode` | `ms-settings:colors` | Personalization → Colors | | ✅ *Choose your mode* |
| `file-extensions` | `ms-settings:developers` | Update and security → For developers | *File Explorer* section; on Windows 10: **test on Windows** | ✅ opens *System → Advanced*; the switch is one click further under *File Explorer* |
| `hidden-files` | `ms-settings:developers` | Update and security → For developers | as above | ✅ as above |
| `taskbar-left` | `ms-settings:taskbar` | Personalization → Taskbar | **Windows 11 only** (Windows 10 has no centred taskbar) | ✅ *Taskbar alignment* |
| `taskbar-search` | `ms-settings:taskbar` | Personalization → Taskbar | **Windows 11 only** (Windows 10: right-click the taskbar) | ✅ *Search* |
| `task-view` | `ms-settings:taskbar` | Personalization → Taskbar | **Windows 11 only** (Windows 10: right-click the taskbar) | ⚠️ no switch named *Task view*; probably renamed (German UI: *Aktive Anwendungen*) – not verified |
| `end-task` | `ms-settings:developers` | Update and security → For developers | **Windows 11 only** | ✅ *End task* on *System → Advanced* |
| `long-paths` | `ms-settings:developers` | Update and security → For developers | **Windows 11 only**; added after the Windows test | ✅ *Enable long paths* on *System → Advanced*; since which Windows 11 version: not documented |
| `sticky-keys` | `ms-settings:easeofaccess-keyboard` | Ease of access → Keyboard | shortcut for Sticky Keys | ✅ the shortcut is one click further under *Sticky keys* |
| `mouse-acceleration` | `ms-settings:mousetouchpad` | Devices → Mouse & touchpad | *Enhance pointer precision*, on older versions behind *Additional mouse settings*: **test on Windows** | ✅ *Enhance pointer precision* |

No Settings page (shown with "one click in the full version"): `consumer-features`, `device-companion-apps`
(policies), `bing-search` (Windows Settings has no switch for web results in Search; `search-permissions` only covers
cloud content search), `activity-history` (`ms-settings:privacy-activityhistory` is in Microsoft's list, but on build
26300 it only opens the Settings home page and the search finds no activity history; removed after the Windows test),
`numlock`, `detailed-bsod`, `verbose-logon`.

Windows test 2026-12-19 (Windows 11 build 26300, CI build `1.1.0-ci.57` of PR #20, registered layout): the state shown
for all 19 tweaks matched the registry (including *Partly* for `numlock`). `location`: all three values of the tweak are
set and the `lfsvc` service is disabled, so Setupwise shows *Active*, but Windows Settings still shows *Location
services: On* – an R-19 question, checked separately. Windows 10 is untested.

Microsoft's list names the URIs and says that *"the availability of some settings pages varies by Windows version and
SKU"*; it does not say which switch is on which page. That each link shows the right switch on Windows 10 and 11 is
**not documented – test on Windows**. Only `ms-settings:` URIs with a plain page name are started
(`SettingsLinks`, through the shell, no arguments); anything else in `tweaks.json` fails validation and is never
started. The state is still read from the registry (`TweakRunner.ReadRegistry`); reading from inside the package is
not virtualized for values the package never wrote, but **whether the state is right in the registered MSIX layout
needs a test on Windows**.

#### Store policies

- **10.2.8**: *"You are required to use supported methods and must obtain user consent to change any user's Windows
  settings … Unsupported methods include but are not limited to use of accessibility APIs or undocumented or
  unsupported APIs in unsupported ways."* Consent: Setupwise only applies what the user picked and confirmed. *Supported
  methods*: documented policy values (`HKLM\SOFTWARE\Policies\…`, used by Group Policy) are a documented admin
  interface; undocumented Explorer values (e.g. `TaskbarAl`, `TaskbarEndTask`) are a grey zone. The policies do not
  draw this line; Ashampoo WinOptimizer and Nova Tweaks show that tweak apps get through (as Win32 apps).
- **10.2** (intro): *"You will not disable any platform safety or comfort features."* Nothing in the policies names
  telemetry or privacy settings; the words "registry", "elevation", "administrator" and "telemetry" do not appear.
  Setupwise's tweaks do not touch security features (R-19).
- **Links to a version outside the Store:** no rule forbids it explicitly. But **10.1.5** allows acquiring *"Other
  products published by you as long as the other products are also distributed through the Microsoft Store and the
  acquisition of those products is through the Store"*, and **10.1.1** forbids misleading customers about features.
  A download link to the full version on GitHub is therefore a risk; a hint **without** link (the listing's website
  field may point to GitHub anyway) is the safe choice.

#### Summary

| Way | Tweaks | Cost | Store review risk | Effort | Test on Windows |
|---|---|---|---|---|---|
| 1 Win32 submission (EXE) | all 19 + elevation, autostart | CA certificate: Certum €69 (set incl. card; renewal price not stated) with real name, or SignPath (declined for now) | low–medium (UniGetUI, PowerToys, tweak apps are in) | M: `/MSStore` switch, Store submission as EXE | silent install, Store-installed copy without own update check |
| 2 MSIX + `allowElevation` | HKLM maybe, HKCU unclear | free | very high (partners/enterprises only) | M | `runas`/auto-elevation, HKCU virtualization |
| 3 MSIX + unvirtualized registry | 10 HKCU at best | free | very high (games only) | S | whether excluded keys reach Explorer |
| 4 process outside the package | 10 HKCU (child `powershell.exe` wrote the real HKCU in the 2026-12-19 test; the app process itself is virtualized) | free | medium (10.2.8, 10.6, "avoid PowerShell") | M | same result with a Store-installed, signed package |
| 5 Tweaks light | 0 applied; about 12–13 via a Settings page, the rest as a hint | free | low | M | every URI on Windows 10 and 11, state read from the package |

## Maintainer checklist

These steps need the maintainer's account and cannot be done by Claude.

1. **Choose the account type – before registering.** Since the new onboarding there are **no registration fees** for
   individual and company accounts. Start at <https://storedeveloper.microsoft.com> (only this entry point uses the
   free flow).
   - **Individual:** Microsoft account + identity check with a government ID and a selfie. Microsoft: *"Choose an
     Individual account if you want to publish apps under your own name."* In practice (2026-10-31) the account's
     publisher display name is **`1J3R0M3`**, not the real name – Partner Center checks that the package's
     `PublisherDisplayName` matches it exactly.
   - **Company:** needs a registered business (D-U-N-S number or official documents) and a work e-mail address on the
     company's domain.
2. **Reserve the name** "Setupwise" in Partner Center (Apps and games → New product → MSIX or PWA app).
3. ~~**Send the product identity to Claude**~~ – done 2026-10-31 (`1J3R0M3.Setupwise`): Product management → Product identity → `Package/Identity/Name`,
   `Package/Identity/Publisher` (`CN=…`) and `Package/Properties/PublisherDisplayName`. They go into
   `installer/msix/identity.json` (they are public in every Store package). A package built with other values is
   rejected on upload (*"PublisherDisplayName … does not match your publisher display name"*).
4. **Release 1.0.0** (see [Package version](#package-version)); the `release.yml` run for `v1.0.0` produces the
   artifact `Setupwise-msix-v1.0.0`. Run the Windows App Certification Kit on it.
5. **Start the submission** and fill in:
   - *Pricing and availability:* free, markets (default: all), public, visible in the Store.
   - *Properties:* category (e.g. *Utilities & tools*); privacy policy URL
     `https://github.com/1J3R0M3/Setupwise/blob/main/PRIVACY.md`; website `https://github.com/1J3R0M3/Setupwise`.
   - *Age ratings:* answer the IARC questionnaire (no user content, no purchases, no ads; the app downloads other
     apps from winget only on the user's request).
   - *Packages:* upload the `.msix`. The warning *"restricted capabilities require approval: runFullTrust"* is
     expected; the justification goes into *Submission options*.
   - *Store listings* (English and German): description that **starts** with the winget/App Installer requirement,
     at least 1 screenshot (4+ recommended, PNG, desktop 1366 × 768 or larger, max. 10) – the CI screenshots
     (`screenshots-store-N`, 1:1 size) are a starting point; a 300 × 300 app tile icon is strongly recommended
     (`assets/setupwise-512.png` scaled).
   - *Submission options → Restricted capabilities:* explain `runFullTrust`, e.g. *"Setupwise is a classic WPF
     desktop app (.NET) packaged as a full-trust desktop app. It needs runFullTrust to run as a desktop process and to
     start winget (Windows Package Manager), which installs and updates the apps the user selects."*
     *Notes for certification:* Setupwise installs the apps the user selects via winget, bundles no software, needs
     no elevation; how to test (pick an app, *Install*).
6. **Submit for certification** and tell Claude the result. When the app is live: R-13 → done, roadmap board → *Done*.

## Updates through GitHub Actions

`.github/workflows/store.yml` uses Microsoft's [Store Developer CLI](https://learn.microsoft.com/windows/apps/publish/msstore-dev-cli/overview)
(`msstore`). The first submission had to be made by hand; updates can go through the API.

| Action | What it does | Started by |
|---|---|---|
| `check` | Signs in, shows the state of the latest submission and whether `draft` and `submit` are possible. Changes nothing. | by hand |
| `draft` | Uploads the MSIX of a release (artifact of its `release.yml` run, kept for 90 days) as a draft, sets *What's new in this version* from `store-listing.md` and replaces the screenshots with those in `docs/store-screenshots`. | every release except betas, or by hand with the tag |
| `submit` | Sends the current draft to certification. | always by hand |

- **While Microsoft is still working on a submission**, `draft` stops without changing anything, because the CLI would
  delete the pending submission first. The GitHub release is not affected; run `draft` by hand with the tag once the
  earlier version is published. `submit` only runs if there is a draft. Checked by `scripts/Assert-StoreSubmission.ps1`.
- **A new draft replaces an existing one**, including one started in Partner Center. It begins as a copy of the last
  published submission and contains only the new package.
- **Do not edit the draft in Partner Center.** Microsoft: a submission created through the API can no longer be changed
  or committed through the API after that, and may end in an error state (then delete it and run `draft` again).
- Only the release notes and the screenshots are taken from the repository. Other changes to the listing (description,
  logos) need a submission of their own in Partner Center.
- **Screenshots:** `msstore` cannot upload local images. `scripts/Set-StoreScreenshots.ps1` marks the old ones as
  `PendingDelete`, adds the new ones as `PendingUpload` and packs them into a ZIP with the MSIX, which the workflow
  uploads to the `FileUploadUrl` of the draft (it replaces the ZIP that `msstore publish` uploaded there). Microsoft
  does not document that a second upload replaces the first; **not yet tested with a real draft**. Look at the
  screenshots of the first such draft in Partner Center (do not edit it) before `submit`.
- The draft job stops before it touches the Store if the release notes belong to another version or a screenshot does
  not meet the limits of the Store. Correct them on
  `main` and run `draft` by hand with the tag.
- **Secrets:** `AZURE_AD_TENANT_ID`, `AZURE_AD_APPLICATION_CLIENT_ID`, `AZURE_AD_APPLICATION_SECRET`, `SELLER_ID`. They
  belong to an app in a Microsoft Entra tenant that is linked in Partner Center (Account settings → Tenants) and has the
  *Manager* role there (User management → Microsoft Entra applications). An individual developer account can link a
  tenant (done 2026-12-20). If signing in fails, check whether the key has expired and add a new one there.

## Only testable on Windows or in Partner Center

**Checked on 2026-10-31** (Windows 11, CI build `0.3.0-ci.18`, registered with `Add-AppxPackage -Register`, no
installer version on the PC):
- Starts from the Start menu entry; the log says `Store, packaged: True`. winget works from inside the package
  (version, list of installed apps, available updates).
- AppData redirection as documented: the real `%APPDATA%\Setupwise` and `%LOCALAPPDATA%\Setupwise` were not created;
  `settings.json`, logs and icon cache are in
  `%LOCALAPPDATA%\Packages\<PackageFamilyName>\LocalCache\{Roaming,Local}\Setupwise`.
- Opening a `.setupwise` file (path with a space) starts the packaged Setupwise with the quoted path as argument.

**Checked on 2026-12-19** (Windows 11 build 26300, CI build `1.1.0-ci.58` of the HKCU test branch, registered layout,
installer version used on this PC before): see the [HKCU test](#way-4-a-process-outside-the-package). The tweaks page
reads the real state; a child `powershell.exe` writes the real HKCU, the app process itself writes a private copy.
New log files landed in the existing real `%LOCALAPPDATA%\Setupwise\Logs`.

**Still open:**
- Windows tweaks (R-25): the *Open in Windows Settings* buttons on Windows 10 and older Windows 11 versions (checked
  on build 26300, see the link table); the HKCU test with a Store-installed, signed package.
- Real winget installs and updates from the packaged app.
- *Open log folder* (should open the `LocalCache` folder above), the imported selection on the page *Your selection*.
- Whether `runas` works from the package (only relevant if self-elevation should come back).
- Sharing settings with an installed installer version.
- The logos in Start menu, taskbar and *Open with*.
- Windows App Certification Kit result.
- Everything in Partner Center: name reservation, package validation (identity, version), certification, IARC rating,
  how the publisher name is shown.

## Sources

- [Understanding how packaged desktop apps run on Windows](https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-behind-the-scenes) – AppData, registry, uninstall
- [Prepare to package a desktop application](https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-prepare) – elevation and Store acceptance
- [App capability declarations](https://learn.microsoft.com/windows/apps/package-and-deploy/app-capability-declarations) – `runFullTrust`, `allowElevation`, `unvirtualizedResources`
- [KNOWN_FOLDER_FLAG](https://learn.microsoft.com/windows/win32/api/shlobj_core/ne-shlobj_core-known_folder_flag) – `KF_FLAG_RETURN_FILTER_REDIRECTION_TARGET`
- [GetCurrentPackageFamilyName](https://learn.microsoft.com/windows/win32/api/appmodel/nf-appmodel-getcurrentpackagefamilyname)
- [Generating MSIX package components](https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-manual-conversion), [MakeAppx.exe](https://learn.microsoft.com/windows/msix/package/create-app-package-with-makeappx-tool)
- [Single-project MSIX](https://learn.microsoft.com/windows/apps/windows-app-sdk/single-project-msix), [Packaging project](https://learn.microsoft.com/windows/msix/desktop/desktop-to-uwp-packaging-dot-net)
- [Application element](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-application), [uap3:FileTypeAssociation](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-uap3-filetypeassociation), [Packaging extensions](https://learn.microsoft.com/windows/apps/desktop/modernize/desktop-to-uwp-extensions)
- [App package requirements](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/app-package-requirements) – signing, version numbers, package types
- [Microsoft Store Policies 7.20](https://learn.microsoft.com/windows/apps/publish/store-policies)
- [Open a developer account](https://learn.microsoft.com/windows/apps/publish/partner-center/open-a-developer-account) – fees, account types
- [Store listing info](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/add-and-edit-store-listing-info) – *What's new in this version* (formerly *Release notes*): per language, max. 1500 characters, leave empty on the first submission; texts per release in `store-listing.md`
- [Create an app submission](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/create-app-submission), [Screenshots and images](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msix/screenshots-and-images)
- [Add-AppxPackage](https://learn.microsoft.com/powershell/module/appx/add-appxpackage) – `-Register`
- Store updates (2026-12-20): [GitHub Actions for the Store](https://learn.microsoft.com/windows/apps/publish/msstore-dev-cli/github-actions),
  [submission API](https://learn.microsoft.com/windows/uwp/monetize/create-and-manage-submissions-using-windows-store-services) – prerequisites, no edits in Partner Center; options checked in the source of
  [msstore-cli 0.4.5](https://github.com/microsoft/msstore-cli/tree/v0.4.5) (`--noCommit`, `--replacePackages`, `--payload`, no local images),
  [image resource and ZIP upload](https://learn.microsoft.com/windows/uwp/monetize/manage-app-submissions), [status values](https://learn.microsoft.com/windows/uwp/monetize/get-status-for-an-app-submission)
- R-25 research (2026-12-19):
  - [MSI/EXE app package requirements](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msi/app-package-requirements), [Upload MSI/EXE packages](https://learn.microsoft.com/windows/apps/publish/publish-your-app/msi/upload-app-packages) – signing, versioned URL, silent install
  - [Flexible virtualization](https://learn.microsoft.com/windows/msix/desktop/flexible-virtualization), [desktop6:RegistryWriteVirtualization](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-desktop6-registrywritevirtualization), [virtualization:ExcludedKeys](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-virtualization-excludedkeys)
  - [UpdateProcThreadAttribute](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute) – `PROC_THREAD_ATTRIBUTE_DESKTOP_APP_POLICY`; [Application element](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-application) – `uap10:RuntimeBehavior`, `uap10:TrustLevel`
  - [Launch Windows Settings](https://learn.microsoft.com/windows/apps/develop/launch/launch-settings-app) – `ms-settings:` URIs
  - [SmartScreen reputation for app developers](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation)
  - [Artifact Signing quickstart](https://learn.microsoft.com/azure/artifact-signing/quickstart) – individuals only in the USA and Canada; [Certum Open Source Code Signing](https://shop.certum.eu/open-source-code-signing.html)
  - [Devolutions/UniGetUI](https://github.com/Devolutions/UniGetUI) – `UniGetUI.iss` (`/MSStore`), `docs/CLI.md`, `.github/workflows/build-release.yml`; Store data via `winget show --source msstore`
