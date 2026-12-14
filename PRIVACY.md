# Privacy policy

*Last updated: 2026-12-14 · [Deutsche Fassung unten](#datenschutzerklärung)*

Setupwise has **no telemetry, no analytics, no account and no servers of its own.**
It does not send any information about you or your PC to the Setupwise project.

## Network connections

| When | To whom | What is transferred | Can be turned off |
|---|---|---|---|
| You search, install or update apps | Microsoft's winget source and the download servers of the respective app vendors (done by `winget`, part of Windows) | What winget needs to find and download the app | Only happens when you ask for it |
| Update notifications, if you turned them on | Microsoft's winget source (done by `winget`) | The same request as when you open the *Updates* page, at the interval you chose, also while Setupwise waits in the notification area | **Off by default:** *Settings → Notifications and background → Notify me about new updates* |
| Showing app icons | The website of the respective app vendor (e.g. `code.visualstudio.com`) | A normal web request for the homepage and the icon file, including your IP address | **Yes:** *Settings → Privacy → Load app icons* |
| At startup (with update notifications also at the interval you chose) | GitHub (`api.github.com`) | A request for the latest Setupwise version, including your IP address | **Yes:** *Settings → Privacy → Check for Setupwise updates*. The Microsoft Store version never makes this request; the Store updates it. |

The privacy policies of those services apply to these requests:
[Microsoft](https://privacy.microsoft.com/privacystatement), [GitHub](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement), and the websites of the app vendors.

## Data stored on your PC

- Settings: `%APPDATA%\Setupwise\settings.json`
- Logs and icon cache: `%LOCALAPPDATA%\Setupwise` (the logs also record which Windows tweaks were applied or undone)
- Selections you save yourself (`*.setupwise` files)
- Only if you turn on *Start with Windows*: the value `Setupwise` under
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`. Turning the option off or uninstalling removes it.

This data never leaves your PC. You can delete the folders at any time; the uninstaller keeps them so that a reinstall remembers your settings.
In the Microsoft Store version, Windows stores new files of these folders in a private location of the app package
and deletes them when you uninstall the app.

---

## Datenschutzerklärung

Setupwise hat **keine Telemetrie, keine Nutzungsanalyse, kein Konto und keine eigenen Server.**
Es werden keine Informationen über dich oder deinen PC an das Setupwise-Projekt gesendet.

### Netzwerkverbindungen

| Wann | Zu wem | Was übertragen wird | Abschaltbar |
|---|---|---|---|
| Du suchst, installierst oder aktualisierst Programme | Die winget-Quelle von Microsoft und die Download-Server der jeweiligen Hersteller (erledigt `winget`, Teil von Windows) | Was winget braucht, um das Programm zu finden und herunterzuladen | Passiert nur auf deinen Wunsch |
| Update-Benachrichtigungen, falls du sie eingeschaltet hast | Die winget-Quelle von Microsoft (erledigt `winget`) | Dieselbe Anfrage wie beim Öffnen der Seite *Updates*, im gewählten Abstand, auch während Setupwise im Infobereich wartet | **Standardmäßig aus:** *Einstellungen → Benachrichtigungen und Hintergrund → Über neue Updates benachrichtigen* |
| Anzeige von Programm-Icons | Die Website des jeweiligen Herstellers (z. B. `code.visualstudio.com`) | Eine normale Web-Anfrage nach Startseite und Icon, inklusive deiner IP-Adresse | **Ja:** *Einstellungen → Datenschutz → Programm-Icons laden* |
| Beim Start (mit Update-Benachrichtigungen auch im gewählten Abstand) | GitHub (`api.github.com`) | Eine Anfrage nach der neuesten Setupwise-Version, inklusive deiner IP-Adresse | **Ja:** *Einstellungen → Datenschutz → Nach Setupwise-Updates suchen*. Die Version aus dem Microsoft Store stellt diese Anfrage nie; sie wird über den Store aktualisiert. |

Für diese Anfragen gelten die Datenschutzerklärungen der jeweiligen Dienste:
[Microsoft](https://privacy.microsoft.com/de-de/privacystatement), [GitHub](https://docs.github.com/de/site-policy/privacy-policies/github-general-privacy-statement) und die Websites der Hersteller.

### Auf deinem PC gespeicherte Daten

- Einstellungen: `%APPDATA%\Setupwise\settings.json`
- Protokolle und Icon-Cache: `%LOCALAPPDATA%\Setupwise` (die Protokolle halten auch fest, welche Windows-Tweaks angewendet oder rückgängig gemacht wurden)
- Auswahldateien, die du selbst speicherst (`*.setupwise`)
- Nur wenn du *Mit Windows starten* einschaltest: der Wert `Setupwise` unter
  `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`. Ausschalten oder Deinstallieren entfernt ihn.

Diese Daten verlassen deinen PC nie. Du kannst die Ordner jederzeit löschen; die Deinstallation behält sie, damit eine Neuinstallation deine Einstellungen kennt.
In der Version aus dem Microsoft Store legt Windows neue Dateien dieser Ordner an einem privaten Ort des App-Pakets ab
und löscht sie, wenn du die App deinstallierst.
