
<p align="center">
  <img src="Installer/Msix/Assets/Square44x44Logo.targetsize-256_altform-unplated.png" width="128" alt="OpenNetMeter-Logo"/>
</p>

<h1 align="center">OpenNetMeter™</h1>

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/English-64748b?style=flat-square" height="26" alt="English"/></a>
  <a href="README.zh-Hans.md"><img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-64748b?style=flat-square" height="26" alt="简体中文"/></a>
  <a href="README.es.md"><img src="https://img.shields.io/badge/Espa%C3%B1ol-64748b?style=flat-square" height="26" alt="Español"/></a>
  <img src="https://img.shields.io/badge/Deutsch-0f766e?style=flat-square" height="26" alt="Deutsch"/>
</p>

Ein einfaches Programm, das Ihre Netzwerk- und Datennutzung überwacht. Gemacht für den durchschnittlichen Windows-Nutzer.
https://opennetmeter.com

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/de%20dark.svg" width="200" alt="Von Microsoft herunterladen"/></a>

[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-support%20OpenNetMeter-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ashfaaq18)

> Dies ist eine Übersetzung. Maßgeblich ist die [englische README](README.md), falls sich beide unterscheiden.

## Beschreibung

Das Programm bietet folgende Funktionen:

- Netzwerkgeschwindigkeit.
- Datenverbrauch der aktuellen Sitzung der Verbindung.
- Datenverbrauch von heute.
- Detaillierter Datenverbrauch für jeden Zeitraum innerhalb der gewählten Verlaufsaufbewahrung (standardmäßig 60 Tage, bis hin zu unbegrenzt), exportierbar als CSV, JSON oder HTML-Bericht.
- Datenverbrauch pro App zwischen Start und Stopp aufzeichnen (z. B. ein Spiele-Download oder ein Videoanruf) und das Ergebnis exportieren.
- Folgt dem Netzwerkadapter, den Windows tatsächlich für den Internetverkehr nutzt, sodass auch Full-Tunnel-VPNs (WireGuard usw.) pro App gezählt werden. Sie können auch einen bestimmten Adapter festlegen.
- Ein tägliches oder monatliches Datenlimit für ein Netzwerk festlegen und eine Benachrichtigung erhalten, wenn es erreicht ist, mit optionaler Vorwarnung.
- Ein Mini-Widget zeigt die Netzwerkgeschwindigkeit sowie Ihren Verbrauch für die Sitzung oder seit einem Datum Ihrer Wahl. Es kann in der Taskleiste sitzen (an jedem Bildschirmrand, auch bei vertikaler Taskleiste) oder als kleines Fenster frei schweben, und es weicht Vollbild-Apps aus.
- Verfügbar auf Englisch, vereinfachtem Chinesisch, Spanisch und Deutsch. Sie möchten eine weitere Sprache oder haben einen Fehler gefunden? Siehe die [Anleitung zum Übersetzen](OpenNetMeter/Localization/README.md) (auf Englisch).

## Installation

### Microsoft Store (empfohlen)

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/de%20dark.svg" width="200" alt="Von Microsoft herunterladen"/></a>

Die Store-Version ist von Microsoft signiert. Sie lässt sich daher ohne Sicherheitswarnungen installieren (auch bei aktivierter Smart App Control) und aktualisiert sich automatisch.

Sie können sie auch mit winget installieren:

```
winget install --id 9NT6DDJJ8D4W --source msstore
```

### MSI-Installationsprogramm

> Dieses Installationsprogramm kann eine Windows-Sicherheitswarnung auslösen, weil es nicht codesigniert ist. Das ist kein Hinweis auf Schadsoftware. Ich habe derzeit kein Codesignaturzertifikat, und solche Zertifikate kosten Geld. Wenn Sie die Datei von der offiziellen GitHub-Release-Seite von OpenNetMeter heruntergeladen haben, können Sie unbesorgt fortfahren. Ist Smart App Control aktiviert, blockiert Windows den Start der unsignierten App; verwenden Sie dann die Version aus dem Microsoft Store.

1. Laden Sie die neueste .msi-Datei von der [Release-Seite](https://github.com/Ashfaaq18/OpenNetMeter/releases) herunter und führen Sie sie aus. Auf einem PC mit Windows on Arm wählen Sie die Datei mit `arm64` im Namen.

> Kein .zip-Format und keine separate Installation der .NET-Laufzeit mehr nötig :)

### Nach der Installation

1. Die Anwendung benötigt Administratorrechte, daher fragt Windows beim Start nach der Erlaubnis.
2. Optional: Um sie mit Windows zu starten, öffnen Sie den Tab „Einstellungen“ und aktivieren Sie „Mit Windows starten“.
3. Installieren Sie entweder die Store-Version oder die MSI, nicht beide. Wenn Sie zur Store-Version wechseln, deinstallieren Sie zuerst die MSI.

## Deinstallation

1. Deinstallieren Sie das Programm einfach über die Systemsteuerung oder über Einstellungen > Apps > Installierte Apps.
(Bei Version 0.12.1 und älter löschen Sie einfach den Ordner.)

## Verwendung/Beispiele

Eine vollständige Produkttour finden Sie unter https://opennetmeter.com/features

## Unterstützung

OpenNetMeter ist kostenlos und wird von einer einzelnen Person entwickelt. Wenn es Ihnen nützt, können Sie es unter https://buymeacoffee.com/ashfaaq18 unterstützen ☕

## Lizenz und Marke

Der Quellcode steht unter der [Apache License 2.0](LICENSE). Der Name OpenNetMeter und das Logo sind Marken des Projektbetreuers und fallen nicht unter diese Lizenz. Wenn Sie das Projekt forken, beachten Sie die [Markenrichtlinie](TRADEMARKS.md) (auf Englisch).
