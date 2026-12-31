# Changelogs

One section per version, newest first. The "Build and Test / Draft MSI" workflow fills the draft release's description
from the section for the `ProductVersion` in `Directory.Build.props`, so add that section when you bump the version.
`scripts/get-release-notes.ps1` prints the result; it adds the "since" heading, the support and security notes and the
compare link, so leave those out here.

## 0.17.1

### Fixes
- OpenNetMeter now closes cleanly when Windows shuts down, restarts or signs out, and saves its settings and the latest usage first. Before, it refused Windows' request to close, so Windows waited about five seconds and then ended it without anything being saved
- Programs that Windows protects, such as antivirus services, now show their own icon in the process lists. Before, they showed a placeholder
- History now shows the icon of programs that are not running. OpenNetMeter keeps a small copy of each program's icon on your PC for this, and deletes the copies with the history

## 0.17.0

### What's new
- OpenNetMeter now speaks Simplified Chinese, Spanish and German. It follows your Windows display language by default, so it may switch language after this update. You can change it anytime in Settings > General > Language (#41)
- Usage limit: set a daily or monthly limit for a network in Settings and get a Windows notification when you reach it, with an optional early warning. If your provider counts 1 GB as 1,000 MB, the limit can count that way too. The status bar and mini widget show the warning too. Traffic is never blocked (#50)
- The mini widget can now sit inside the Windows taskbar, next to the notification area, on any screen edge. Click it to open the main window and hover for speeds and totals. On Windows 11 you can also drag it to slide it along the bar; on Windows 10 its place is fixed. Switch with "Move to taskbar" / "Make floating" in the widget's menu, or with Position in Settings > Mini widget. New installs start in the taskbar; if you already use the floating widget, it stays floating. On Windows 10, when the taskbar is too short to hold the widget and still leave room for your apps, the widget floats until there is room (#120)
- The mini widget no longer covers full-screen apps: the taskbar widget disappears with the taskbar, and the floating widget hides while a full-screen app is showing ("Hide in full screen", on by default) (#120)
- Find a process: a search box in the Name column of the Summary and History lists narrows the list as you type. Ctrl+F jumps to it and Esc clears it. It only hides rows, so totals and exports still cover everything
- Microsoft Store version: OpenNetMeter now updates while it is running. It asks the Store for a new version a few minutes after it starts and every six hours, installs it in the background and restarts in the tray. When Windows does not allow that, or the main window is open, you get a notification and an "Install update" button in Settings instead. Before, the Store could only update the app once it was closed, and it runs all day

### Fixes
- OpenNetMeter no longer closes by itself three days after you sign in when it starts with Windows. Existing installs are repaired automatically the next time the app starts, thanks to @twzchi
- OpenNetMeter now starts on Windows 10 that is behind on Windows updates. Before, on newer processors it closed right after launch, without a message, when Windows was missing an update from 2023
- The main window now fits small or heavily scaled screens. Before, it could open with its title bar above the top of the screen, where it could not be dragged back
- Traffic is now counted on every address of your network adapter. Before, OpenNetMeter recognised one IPv4 and one IPv6 address per adapter, so traffic that used another one was missed. This matters mostly on IPv6 networks, where an adapter has several addresses
- Device discovery on your local network (multicast and broadcast traffic) now counts as Private, not Public, under "Monitor these networks"
- The last data a program sends as it exits is now counted under that program instead of "System"

### Improvements
- Summary's Active Processes list is now ordered by live speed, so whatever is using the network right now is at the top. Clicking a column header still sorts by that column, thanks to @twzchi
- Exported HTML reports are written in the app's language. CSV and JSON exports stay the same in every language
- Small memory optimisation when showing data sizes, thanks to @ImmortalWhiteIsBack (#134)
- Dragging the floating mini widget, or moving its transparency slider, is lighter: settings are no longer written to disk on every movement
- Added a trademark policy for the OpenNetMeter name and logo (TRADEMARKS.md)
- The README is now also in Simplified Chinese, Spanish and German, with buttons under the title to switch between them
- The privacy policy now covers the Microsoft Store version's update check (PRIVACY.md)
- The installer is larger (about 62 MB) because of the Windows components that notifications need

## 0.16.1

### Fixes
- Usage is now saved after midnight. Before, if OpenNetMeter kept running past midnight, the new day's usage wasn't saved to History until your network reconnected or the app restarted. This also affected earlier versions
- Switching networks (turning a VPN on or off, Wi-Fi to Ethernet, or pinning an adapter) no longer loses the traffic during the switch: capture keeps running instead of restarting
- Fixed the speed occasionally showing 0 and then double the real value
- Fixed apps whose names differ only in capitalisation stopping the per-second updates
- Disconnecting or closing the app now saves the last second of usage
- Usage that can't be saved right away is retried and kept under the right network
- Old history is now cleaned up on schedule even when the app runs for days without restarting
- New apps appearing in the process list no longer briefly block the mini widget (process icons now load in the background)
- History now opens on the network you're connected to, showing the last 7 days up to today

### Improvements
- Faster startup: the mini widget appears sooner after you sign in, and the main window now opens almost instantly the first time (it is prepared in the background)
- Lower memory use: about 90–190 MB less, by drawing the app without the GPU
- Lower CPU use: the speed chart redraws at most about 30 times a second, and the app does less work while its window is hidden
- Lighter, faster saving of usage history, and History and the Usage From totals now load in the background
- Added a "Support OpenNetMeter ☕" link in Settings and the About dialog
- Upgraded to .NET 11
- The installer is larger (about 56 MB) because the app now ships pre-compiled, which is part of what makes it start faster

## 0.16.0

### What's new
- Record traffic: use Record / Stop in the Active Processes header to capture per-process usage between two points in time. Stopping shows a results window you can export (#44)
- Export your usage history as CSV, JSON or a self-contained HTML report. History exports the selected profile and date range, and Settings exports everything (#119)
- Configurable history retention: 60 days (default), 180 days, 1 year or Forever (#119)
- Smarter network adapter choice: OpenNetMeter now follows the adapter Windows actually routes internet traffic through, so full-tunnel VPNs (WireGuard and similar) are counted per app. It re-checks when routes change, and you can also pin a specific adapter in Settings (#15)
- The mini widget's total can now show usage since a date you choose, not just the current session (#125)
- History shows which profile and time the results were last filtered for
- The status bar dot shows whether a network adapter is active

### Fixes
- Only one copy of OpenNetMeter runs at a time. Opening it again brings up the running window instead of starting a second capture (#117)
- Starting minimized (/StartMinimized) now really starts in the tray
- The installer now installs the 64-bit app to Program Files instead of Program Files (x86). Upgrading removes the old install and keeps your history and settings
- Start with Windows keeps working after upgrading from an older version
- Usage From and Weekly Trend no longer drop to zero while disconnected; they keep showing the last network's usage
- Usage From can be set to today after midnight without restarting the app
- Each Wi-Fi adapter now shows its own network name, and network names no longer depend on the Windows display language
- Network profiles in History now reload correctly when the network changes
- Delete All now reliably removes the database file
- Faster history cleanup on large databases
- Updated vulnerable third-party dependencies

### Improvements
- The Settings page is reorganised into four cards: General, Mini widget, Network monitoring, and History & data
- Dialogs work better from the keyboard: focus moves into them, Tab stays inside, and Esc cancels
- Upgraded to .NET 10
- Updated the privacy policy to cover history retention, data export and the update check

## 0.15.0

### What's new
- Replaced the previous graphing approach with a custom-drawn speed chart for more control and cleaner rendering
- Added a weekly trend card to the summary view
- Added sortable table controls and cleaner stat row components
- Added search about process online to the summary and history tables
- Added fallback icons when a process icon cannot be loaded

### Fixes
- Fixed Windows freezes during high-throughput network capture
- Fixed access-denied and race-condition issues while loading process icons
- Fixed repeated task scheduler errors on repeated app launches
- Fixed UI update dispatch issues for summary values when network state changes
- Fixed startup issues after reconnects and history profile reloads
- Fixed SQLite cleanup before deleting usage data
- Fixed mini-widget position persistence and restoration
- Fixed recovery of windows that were moved off-screen
- Fixed default settings for the mini-widget transparency slider
- Improved database error handling and startup robustness

### Improvements
- Cleaned up the installer and removed the unnecessary .NET runtime compatibility gate
- Refined theme colors and light-mode styling
- Improved summary/history table wrapping for long process names
- Updated DatePicker styling and visual polish
- Adjusted main window sizing and general UI spacing
- Improved graph readability with Y-axis labeling and text scaling
- Continued migration toward the Avalonia-based app structure
- Improved tray, widget, and overall app lifecycle behavior
- Updated packaging and build flow for the Avalonia-published release

---

Older versions: https://github.com/Ashfaaq18/OpenNetMeter/releases
