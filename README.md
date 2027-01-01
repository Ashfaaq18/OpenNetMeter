
<p align="center">
  <img src="Installer/Msix/Assets/Square44x44Logo.targetsize-256_altform-unplated.png" width="128" alt="OpenNetMeter logo"/>
</p>

<h1 align="center">OpenNetMeter™</h1>

<p align="center">
  <img src="https://img.shields.io/badge/English-0f766e?style=flat-square" height="26" alt="English"/>
  <a href="README.zh-Hans.md"><img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-64748b?style=flat-square" height="26" alt="简体中文"/></a>
  <a href="README.es.md"><img src="https://img.shields.io/badge/Espa%C3%B1ol-64748b?style=flat-square" height="26" alt="Español"/></a>
  <a href="README.de.md"><img src="https://img.shields.io/badge/Deutsch-64748b?style=flat-square" height="26" alt="Deutsch"/></a>
</p>

A simple program to monitor your network/data usage. Made for the average windows user.
https://opennetmeter.com

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Get it from Microsoft"/></a>

[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-support%20OpenNetMeter-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ashfaaq18)

## Description

This program provides the following features,

- network speed.
- current connection's session data usage.
- Data usage for today.
- retrieve detailed data usage for any date range within your chosen history retention (60 days by default, up to forever), and export it as CSV, JSON or an HTML report.
- record per-app data usage between Start and Stop (e.g. a game download or a video call), and export the result.
- follows the network adapter Windows actually uses for internet traffic, so full-tunnel VPNs (WireGuard etc.) are counted per app. You can also pin a specific adapter.
- set a daily or monthly usage limit for a network and get a notification when you reach it, with an optional early warning.
- A mini widget to show the network speed, plus your usage for the session or since a date you choose. It can sit inside the taskbar (on any screen edge, including a vertical taskbar) or float anywhere as a small window, and it gets out of the way of full-screen apps.
- available in English, Simplified Chinese, Spanish and German. Want another language, or found a mistake? See [how to translate](OpenNetMeter/Localization/README.md).

## Installation

### Microsoft Store (recommended)

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Get it from Microsoft"/></a>

The Store version is signed by Microsoft, so it installs without security warnings (even with Smart App Control on) and updates automatically.

You can also install it with winget:

```
winget install --id 9NT6DDJJ8D4W --source msstore
```

### MSI installer

> This installer may trigger a Windows security warning because it is not code-signed. This is not a sign of malware. I do not currently have a code-signing certificate, and those cost money. If you downloaded this from the official OpenNetMeter GitHub release page, it is safe to continue. If Smart App Control is on, Windows blocks the unsigned app from starting; use the Microsoft Store version instead.

1. Download the latest .msi from the [releases page](https://github.com/Ashfaaq18/OpenNetMeter/releases) and run it. On a Windows on Arm PC, take the one with `arm64` in its name.

> no more .zip format and a separate .net runtime installation required :)

### After installing

1. This application requires admin privileges, so Windows asks for permission when it starts.
2. Optional : To add this as a startup program, go to the settings tab and tick the checkbox.
3. Install either the Store version or the MSI, not both. If you switch to the Store version, uninstall the MSI first.

## Uninstallation

1. simply uninstall from the control panel, or from Settings > Apps > Installed apps.
(for versions before, 0.12.1 and below, Simply delete the folder.)
    
## Usage/Examples

see https://opennetmeter.com/features for a full product tour

## Support

OpenNetMeter is free and built by one person. If it's useful to you, you can support it at https://buymeacoffee.com/ashfaaq18 ☕

## License and trademark

The source code is licensed under the [Apache License 2.0](LICENSE). The OpenNetMeter name and logo are trademarks of the project's maintainer and are not covered by that license. If you fork the project, see the [trademark policy](TRADEMARKS.md).



