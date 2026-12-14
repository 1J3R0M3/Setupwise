<p align="center">
  <img src="assets/setupwise-256.png" width="112" alt="Setupwise-Logo">
</p>

<h1 align="center">Setupwise</h1>

<p align="center">
  <b>Deinen neuen Windows-PC in Minuten einrichten.</b><br>
  Programme anhaken, auf <i>Installieren</i> klicken, Kaffee holen.
</p>

<p align="center">
  <a href="https://github.com/1J3R0M3/Setupwise/releases/latest"><img src="https://img.shields.io/github/v/release/1J3R0M3/Setupwise?include_prereleases&label=download&color=0067c0" alt="Neuestes Release"></a>
  <a href="https://github.com/1J3R0M3/Setupwise/releases"><img src="https://img.shields.io/github/downloads/1J3R0M3/Setupwise/total?color=0067c0" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0067c0" alt="Windows 10 und 11">
  <a href="https://github.com/1J3R0M3/Setupwise/actions/workflows/ci.yml"><img src="https://github.com/1J3R0M3/Setupwise/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPLv3-blue" alt="Lizenz: GPL v3"></a>
</p>

<p align="center">
  <a href="https://github.com/1J3R0M3/Setupwise/releases/latest"><b>Download</b></a> ·
  <a href="#funktionen">Funktionen</a> ·
  <a href="#häufige-fragen">Häufige Fragen</a> ·
  <a href="README.md">English</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-start.png">
    <img src="docs/screenshots/de-light-start.png" width="860" alt="Startseite von Setupwise mit den ausgewählten Profilen Grundausstattung und Homeoffice">
  </picture>
</p>

---

Ein neuer PC heißt meistens: ein Nachmittag lang dasselbe Spiel. Browser auf, Download-Seite suchen, an den falschen
„Download“-Buttons vorbeiklicken, fünfmal *Weiter*, Toolbar abwählen – und dann das nächste Programm. Setupwise macht
daraus eine Checkliste. Du hakst an, was du brauchst, klickst auf *Installieren*, und Setupwise installiert ein
Programm nach dem anderen, während du etwas anderes machst.

Im Hintergrund arbeitet **winget**, die Paketverwaltung, die Microsoft in Windows eingebaut hat. Jedes Programm kommt
aus der offiziellen winget-Quelle, die auf den Installer des Herstellers verweist. Setupwise lädt selbst keine
Installer herunter.

<!-- TODO: ein paar Sätze in deinen eigenen Worten: warum du Setupwise gebaut hast, für wen (Familien-PCs?
     Neuinstallationen?), was dich an den bestehenden Tools gestört hat. Das macht die Seite zu deiner. -->

## Funktionen

### Programme in Sekunden aussuchen

Über 250 bekannte Programme in 10 Kategorien, jedes mit kurzer Beschreibung – Browser, Kommunikation, Dokumente,
Spiele, Multimedia, Entwicklung, Profi-Tools und mehr. Echte Programm-Icons helfen, das richtige schnell zu finden.
Nicht dabei? Dann durchsuchst du den kompletten winget-Katalog mit tausenden Programmen.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-category.png">
    <img src="docs/screenshots/de-light-category.png" width="760" alt="Die Kategorie Browser mit Programm-Icons und Beschreibungen">
  </picture>
</p>

### Mit einem Profil starten

*Grundausstattung*, *Homeoffice*, *Gaming-PC*, *Creator* und *Entwickler*: Ein Klick hakt alles an, was zusammengehört.
Was du nicht brauchst, wählst du wieder ab, was fehlt, kommt dazu.

### Vor dem Installieren alles im Blick

Unter *Deine Auswahl* steht jedes Programm, das du angehakt hast. Per Rechtsklick legst du fest, für wen es installiert
wird (nur für dich oder für alle Benutzer) und wie (still oder mit dem Installer-Assistenten des Herstellers).
Setupwise merkt sich das für jedes Programm.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-selection.png">
    <img src="docs/screenshots/de-light-selection.png" width="760" alt="Deine Auswahl mit zehn Programmen, bereit zum Installieren">
  </picture>
</p>

### Windows-Tweaks

Telemetrie und Bing-Ergebnisse im Startmenü abschalten, Dateiendungen anzeigen, Taskleisten-Icons nach links,
*Task beenden* in der Taskleiste und mehr – 19 Tweaks auf Basis von [WinUtil](https://github.com/ChrisTitusTech/winutil).
Setupwise zeigt, welche schon aktiv sind, legt auf Wunsch vorher einen Wiederherstellungspunkt an, und jeder Tweak
lässt sich mit einem Klick rückgängig machen.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-tweaks.png">
    <img src="docs/screenshots/de-light-tweaks.png" width="760" alt="Windows-Tweaks mit ihrem aktuellen Zustand">
  </picture>
</p>

### Und nach der Einrichtung

- **Updates** – zeigt, für welche installierten Programme es neue Versionen gibt, und aktualisiert alle auf einmal.
- **Pakete ignorieren** – eine einzelne Version überspringen oder die Updates eines Programms dauerhaft ignorieren.
- **Installierte Programme** – per Rechtsklick neu installieren, reparieren oder deinstallieren.
- **Einrichtung mitnehmen** – Auswahl als `.setupwise`-Datei speichern und auf dem nächsten PC öffnen.
- **Eigene Kategorien** – eigene Listen anlegen, z. B. „Mamas Laptop“ oder „Arbeits-PC“.
- **Für Fortgeschrittene** – Installationsoptionen (für wen, Architektur, Sprache des Installers), eine Konsole für
  eigene winget-Befehle und ein ausführliches Protokoll.
- **Fühlt sich an wie Windows 11** – Mica, heller und dunkler Modus, Deutsch und Englisch.

## Herunterladen und installieren

1. **`Setupwise-x.y.z-Setup-x64.exe`** aus dem [neuesten Release](https://github.com/1J3R0M3/Setupwise/releases/latest) herunterladen.
2. Ausführen und dem Assistenten folgen. Adminrechte sind nicht nötig.

Lieber ohne Installation? Die **portable ZIP** von derselben Seite läuft aus jedem Ordner.

**Voraussetzungen:** Windows 10 (ab 1809) oder Windows 11, x64, und der *App-Installer* aus dem Microsoft Store.
Er ist auf aktuellen Windows-Versionen vorinstalliert; fehlt er, zeigt Setupwise dir, wo du ihn bekommst.

> [!NOTE]
> Die Releases von Setupwise bis einschließlich 1.1.0 sind nicht signiert, deshalb kann Windows SmartScreen beim
> ersten Start warnen. Dann *Weitere Informationen → Trotzdem ausführen* wählen. Den Download kannst du mit
> `SHA256SUMS.txt` von der Release-Seite prüfen.

### Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).
Kostenlose Code-Signierung durch SignPath.io, Zertifikat von der SignPath Foundation. Was signiert wird, Rollen und
Freigabe: [CODE_SIGNING.md](CODE_SIGNING.md) (auf Englisch). Der Antrag bei der SignPath Foundation läuft.
Datenschutz: [PRIVACY.md](PRIVACY.md#datenschutzerklärung).

## Häufige Fragen

<details>
<summary><b>Woher kommen die Programme? Ist das sicher?</b></summary>

Setupwise ruft für jedes ausgewählte Programm `winget install --id <Programm> --exact` auf. winget lädt den Installer
von der Adresse des Herstellers, die in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) hinterlegt
ist, und prüft vor dem Start seine SHA-256-Prüfsumme. Im Katalog stehen nur bekannte Programme von den offiziellen
Herstellern – keine Testversions-Fallen, keine Adware.
</details>

<details>
<summary><b>Brauche ich Adminrechte?</b></summary>

Für Setupwise selbst nicht. Manche Programme brauchen sie zum Installieren; dann fragt Windows mit dem gewohnten
Dialog nach. Damit nicht mehrere Abfragen hintereinander kommen, kannst du Setupwise als Administrator starten
(*Einstellungen → Erweitert*).
</details>

<details>
<summary><b>Was schickt Setupwise ins Internet?</b></summary>

Keine Telemetrie, kein Konto. Außer winget selbst lädt Setupwise nur Programm-Icons von den Websites der Hersteller
und fragt bei GitHub nach einer neuen Setupwise-Version. Beides lässt sich abschalten. Details in der
[Datenschutzerklärung](PRIVACY.md#datenschutzerklärung).
</details>

<details>
<summary><b>Was ist anders als bei WinUtil oder UniGetUI?</b></summary>

Beide sind großartige Tools, und Setupwise übernimmt Ideen von ihnen: Die Katalog-Kategorien und die Tweaks stammen aus
[WinUtil](https://github.com/ChrisTitusTech/winutil), das Ignorieren von Paketen funktioniert wie in
[UniGetUI](https://github.com/Devolutions/UniGetUI). Setupwise will einfacher sein: ein Fenster, verständliche
Sprache, sinnvolle Voreinstellungen – damit du es auch jemandem geben kannst, der noch nie von einer Paketverwaltung
gehört hat.
</details>

<details>
<summary><b>Kann ich die Windows-Tweaks rückgängig machen?</b></summary>

Ja. Jeder Tweak lässt sich rückgängig machen, und Setupwise kann vorher einen Windows-Wiederherstellungspunkt anlegen.
</details>

## Mitmachen

Beiträge sind sehr willkommen – besonders **neue Programme für den Katalog** und **Übersetzungen**. Für beides braucht
man keine C#-Kenntnisse. Einen Fehler gefunden oder fehlt ein Programm?
[Issue anlegen](https://github.com/1J3R0M3/Setupwise/issues/new/choose). Mehr dazu in [CONTRIBUTING.md](CONTRIBUTING.md)
(auf Englisch), Sicherheitslücken bitte wie in [SECURITY.md](SECURITY.md) beschrieben melden.

## Lizenz und Dank

Setupwise ist freie Software unter der [GNU General Public License v3.0](LICENSE) oder neuer.
Die Katalog-Kategorien und die Windows-Tweaks basieren auf [WinUtil](https://github.com/ChrisTitusTech/winutil) von
Chris Titus Tech (MIT-Lizenz), siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Setupwise steht in keiner Verbindung zu Microsoft. Die installierten Programme stammen von ihren Herstellern und
unterliegen deren Lizenzen.
