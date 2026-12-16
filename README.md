# Tempo — Windows desktop calendar
Useful Quiet Windows 11 development-preview widget with read-only iCloud CalDAV synchronization. Currently a floating WinForms tool window, not a native desktop-layer widget.

## Install and update
Download a versioned ZIP from [GitHub Releases](https://github.com/Useful-Quiet/Tempo/releases), extract and run Tempo.exe for per-user installation. Check for updates in Tempo for subsequent releases. Updater verifies package size, GitHub SHA-256 digest and executable assembly version. Unsigned development previews may produce Windows trust warnings.

## Features
- Month + agenda, month, agenda and week views; event details and multi-day/all-day events.
- Apple Account and app-specific password; shared calendar discovery and server-expanded recurrence.
- Calendar visibility, color overrides/reset, manual and automatic sync (1/5/15/30 minutes), last-sync status and encrypted offline cache.
- Solid Classic/Earth palettes, system/light/dark themes, corner options, optional animations, position/size lock, tray and startup controls.
- Send behind windows lowers the floating window. Native desktop anchoring, multiple instances and event editing are not implemented. Acrylic is intentionally disabled.

## Data and privacy
Executable: `%LOCALAPPDATA%\Programs\Tempo\Tempo.exe`. Settings: `%LOCALAPPDATA%\Tempo\settings.txt`. Credentials (icloud.dat), calendar-cache.dat and calendar-preferences.dat use Windows DPAPI CurrentUser encryption. Disconnect iCloud to clear account/cache data. Updates and uninstall retain local data; uninstall is not data erasure. Never share these files.

## Build
Run build.ps1 in Windows PowerShell with the Windows .NET Framework compiler. GitHub Actions packages Tempo-<version>.zip. Ordinary commits do not request builds. Release-request pushes and default manual dispatch build unpublished candidates; explicit publication requires acceptance. Use only one trigger per candidate. See PROJECT.md and CHANGELOG.md.

## Attribution
See LICENSE and LICENSE-Cubby.txt for original contributions and Cubby/Prysm Folder by Peteboii (MIT) attribution.
