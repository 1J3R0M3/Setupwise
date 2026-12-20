<p align="center">
  <img src="assets/setupwise-256.png" width="112" alt="Setupwise-Logo">
</p>

<h1 align="center">Setupwise</h1>

<p align="center">
  <b>Deinen neuen Windows-PC in Minuten einrichten.</b><br>
  Programme anhaken, auf <i>Installieren</i> klicken und laufen lassen.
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
  <a href="https://apps.microsoft.com/detail/9NX4ZQZ31PSJ"><b>Microsoft Store</b></a> ·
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

Ein neuer PC heißt meistens einen Nachmittag lang dasselbe. Browser auf, Download-Seite suchen, an den falschen
„Download“-Buttons vorbeiklicken, fünfmal *Weiter*, Toolbar abwählen. Dann das nächste Programm. Setupwise macht
daraus eine Checkliste. Du hakst an, was du brauchst, klickst auf *Installieren*, und Setupwise installiert ein
Programm nach dem anderen. Du kannst in der Zeit was anderes machen.

Im Hintergrund läuft winget, die Paketverwaltung, die Microsoft direkt in Windows eingebaut hat. Jedes Programm kommt
aus der offiziellen winget-Quelle, und die verweist auf den Installer des Herstellers. Setupwise selbst lädt keine
Installer herunter.

<!-- [FEHLT: ein paar Sätze in meinen eigenen Worten, warum ich Setupwise gebaut habe und für wen es gedacht ist] -->

## Funktionen

### Programme aussuchen

Über 250 bekannte Programme in 10 Kategorien, jedes mit einer kurzen Beschreibung. Browser, Kommunikation,
Dokumente, Spiele, Multimedia, Entwicklung, Profi-Tools und mehr. Die echten Programm-Icons helfen, das richtige
schnell zu finden. Ist ein Programm nicht dabei, kannst du den kompletten winget-Katalog mit tausenden Programmen
durchsuchen.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-category.png">
    <img src="docs/screenshots/de-light-category.png" width="760" alt="Die Kategorie Browser mit Programm-Icons und Beschreibungen">
  </picture>
</p>

### Mit einem Profil starten

Es gibt fünf Profile: *Grundausstattung*, *Homeoffice*, *Gaming-PC*, *Creator* und *Entwickler*. Ein Klick auf ein
Profil hakt alle Programme an, die dazugehören. Was du nicht brauchst, nimmst du wieder raus, und was fehlt, kommt dazu.

### Vor dem Installieren alles im Blick

Unter *Deine Auswahl* steht jedes Programm, das du angehakt hast. Per Rechtsklick legst du fest, für wen es installiert
wird (nur für dich oder für alle Benutzer) und wie (still oder mit dem Assistenten des Herstellers). Setupwise merkt
sich das pro Programm.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-selection.png">
    <img src="docs/screenshots/de-light-selection.png" width="760" alt="Deine Auswahl mit zehn Programmen, bereit zum Installieren">
  </picture>
</p>

### Windows-Tweaks

Es gibt 19 Tweaks auf Basis von [WinUtil](https://github.com/ChrisTitusTech/winutil). Zum Beispiel Telemetrie und
Bing-Ergebnisse im Startmenü abschalten, Dateiendungen anzeigen, die Taskleisten-Icons nach links holen oder
*Task beenden* in die Taskleiste bringen. Setupwise zeigt, welche Tweaks schon aktiv sind, und legt auf Wunsch vorher
einen Wiederherstellungspunkt an. Jeder Tweak lässt sich mit einem Klick rückgängig machen. Die
[Version aus dem Microsoft Store](#herunterladen-und-installieren) zeigt nur ihren Zustand.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/de-dark-tweaks.png">
    <img src="docs/screenshots/de-light-tweaks.png" width="760" alt="Windows-Tweaks mit ihrem aktuellen Zustand">
  </picture>
</p>

### Nach der Einrichtung

- Updates: zeigt, für welche installierten Programme es eine neue Version gibt, und aktualisiert alle auf einmal.
- Pakete ignorieren: eine einzelne Version überspringen oder die Updates eines Programms dauerhaft ignorieren.
- Installierte Programme: per Rechtsklick neu installieren, reparieren oder deinstallieren.
- Einrichtung mitnehmen: die Auswahl als `.setupwise`-Datei speichern und auf dem nächsten PC öffnen.
- Eigene Kategorien: eigene Listen anlegen, z. B. „Mamas Laptop“ oder „Arbeits-PC“.
- Für Fortgeschrittene gibt es Installationsoptionen (für wen, Architektur, Sprache des Installers), eine Konsole für
  eigene winget-Befehle und ein ausführliches Protokoll.
- Setupwise sieht aus wie Windows 11, mit Mica und hellem und dunklem Modus. Die App gibt es auf Deutsch und Englisch.

## Herunterladen und installieren

Setupwise gibt es in zwei Versionen. Beide entstehen aus dem Code in diesem Repository und installieren Programme auf
dieselbe Weise. Die Store-Version kann weniger, weil Store-Apps Windows-Einstellungen nur eingeschränkt ändern und
nur eingeschränkt als Administrator laufen können.

| | Vollversion (Installer oder ZIP) | Version aus dem Microsoft Store |
|---|---|---|
| Hier bekommst du sie | [GitHub-Releases](https://github.com/1J3R0M3/Setupwise/releases/latest) | [Microsoft Store](https://apps.microsoft.com/detail/9NX4ZQZ31PSJ) |
| Programme aussuchen, installieren, aktualisieren | ja | ja, mit ein paar Programmen weniger im Katalog |
| Windows-Tweaks | anwenden und rückgängig machen | zeigt den Zustand und öffnet die passende Seite der Windows-Einstellungen |
| Setupwise als Administrator starten | ja | nein, Installer fragen trotzdem nach, wenn sie Adminrechte brauchen |
| Mit Windows starten | ja, anfangs aus | nein |
| Updates von Setupwise | meldet neue Versionen | installiert der Store |
| Signiert | noch nicht | ja, von Microsoft |

### Vollversion

1. `Setupwise-x.y.z-Setup-x64.exe` aus dem [neuesten Release](https://github.com/1J3R0M3/Setupwise/releases/latest) herunterladen.
2. Ausführen und dem Assistenten folgen. Adminrechte brauchst du dafür nicht.

Wenn du nichts installieren willst, gibt es auf derselben Seite auch eine portable ZIP. Die läuft aus jedem Ordner.

### Version aus dem Microsoft Store

Öffne [Setupwise im Microsoft Store](https://apps.microsoft.com/detail/9NX4ZQZ31PSJ) und klick auf *Installieren*.

### Voraussetzungen

Du brauchst Windows 10 (ab 1809) oder Windows 11 auf x64 und den *App-Installer* aus dem Microsoft Store. Der ist auf
aktuellen Windows-Versionen schon drauf. Fehlt er, zeigt dir Setupwise, wo du ihn bekommst.

> [!NOTE]
> Die Vollversion ist noch nicht signiert. Deshalb kann Windows SmartScreen beim ersten Start warnen.
> Klick dann auf *Weitere Informationen* und *Trotzdem ausführen*. Wenn du den Download prüfen willst, vergleich ihn
> mit `SHA256SUMS.txt` von der Release-Seite.

### Code signing policy

Die Releases auf GitHub sind noch nicht signiert: Die SignPath Foundation hat unseren Antrag vorerst abgelehnt, weil Setupwise noch
zu wenig bekannt ist. Was später signiert wird, wer welche Rolle hat und wie Releases freigegeben werden, steht in
[CODE_SIGNING.md](CODE_SIGNING.md) (auf Englisch). Die Datenschutzerklärung findest du in [PRIVACY.md](PRIVACY.md#datenschutzerklärung).

## Häufige Fragen

<details>
<summary><b>Woher kommen die Programme? Ist das sicher?</b></summary>

Setupwise ruft für jedes ausgewählte Programm `winget install --id <Programm> --exact` auf. winget lädt den Installer
von der Adresse des Herstellers, die in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) hinterlegt
ist, und prüft vor dem Start seine SHA-256-Prüfsumme. Im Katalog stehen nur bekannte Programme von den offiziellen
Herstellern. Keine Testversions-Fallen, keine Adware.
</details>

<details>
<summary><b>Brauche ich Adminrechte?</b></summary>

Für Setupwise selbst nicht. Manche Programme brauchen sie zum Installieren, dann fragt Windows ganz normal nach. Wenn
du nicht mehrere Abfragen hintereinander willst, starte Setupwise direkt als Administrator (*Einstellungen → Erweitert*, nur in der Vollversion).
</details>

<details>
<summary><b>Was schickt Setupwise ins Internet?</b></summary>

Keine Telemetrie, kein Konto. Außer winget selbst lädt Setupwise nur Programm-Icons von den Websites der Hersteller
und fragt bei GitHub nach, ob es eine neue Version gibt. Beides kannst du abschalten. Details stehen in der
[Datenschutzerklärung](PRIVACY.md#datenschutzerklärung).
</details>

<details>
<summary><b>Was ist anders als bei WinUtil oder UniGetUI?</b></summary>

Beide sind gute Tools, und Setupwise übernimmt einiges von ihnen. Die Katalog-Kategorien und die Tweaks stammen aus
[WinUtil](https://github.com/ChrisTitusTech/winutil), das Ignorieren von Paketen funktioniert wie in
[UniGetUI](https://github.com/Devolutions/UniGetUI). Setupwise soll aber einfacher sein. Ein Fenster, verständliche
Sprache und sinnvolle Voreinstellungen, damit du es auch jemandem geben kannst, der noch nie von einer Paketverwaltung
gehört hat.
</details>

<details>
<summary><b>Kann ich die Windows-Tweaks rückgängig machen?</b></summary>

Ja. Jeder Tweak lässt sich rückgängig machen, und Setupwise kann vorher einen Windows-Wiederherstellungspunkt anlegen.
</details>

## Mitmachen

Setupwise wird von einer Person gebaut, mit viel Hilfe von einem KI-Programmierassistenten (Claude Code). Es ist ein
Freizeitprojekt, Antworten können also ein paar Tage dauern.

Jede Hilfe ist willkommen:

- Einen Fehler oder etwas Unklares melden: [Issue anlegen](https://github.com/1J3R0M3/Setupwise/issues/new/choose).
- Ein Programm für den Katalog vorschlagen oder selbst eintragen. Dafür änderst du nur eine JSON-Datei.
- Setupwise in deine Sprache übersetzen. C#-Kenntnisse brauchst du dafür nicht.
- Einen Fehler beheben oder eine Funktion bauen. Issues mit dem Label
  [good first issue](https://github.com/1J3R0M3/Setupwise/labels/good%20first%20issue) sind ein guter Einstieg.

Wie das geht, steht in [CONTRIBUTING.md](CONTRIBUTING.md) (auf Englisch). Sicherheitslücken bitte so melden, wie es
in [SECURITY.md](SECURITY.md) beschrieben ist.

## Lizenz und Dank

Setupwise ist freie Software unter der [GNU General Public License v3.0](LICENSE) oder neuer.
Die Katalog-Kategorien und die Windows-Tweaks basieren auf [WinUtil](https://github.com/ChrisTitusTech/winutil) von
Chris Titus Tech (MIT-Lizenz), siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
Setupwise steht in keiner Verbindung zu Microsoft. Die installierten Programme stammen von ihren Herstellern und
unterliegen deren Lizenzen.
