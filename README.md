# Tempo — Windows desktop calendar
Useful Quiet Windows 11 development-preview widget with read-only iCloud CalDAV synchronization and HTTPS iCalendar subscriptions. Currently a floating WinForms tool window, not a native desktop-layer widget.

## Install and update
Download a versioned ZIP from [GitHub Releases](https://github.com/Useful-Quiet/Tempo/releases), extract and run Tempo.exe for per-user installation. Check for updates in Tempo for subsequent releases. Updater verifies package size, GitHub SHA-256 digest and executable assembly version. Unsigned development previews may produce Windows trust warnings.

## Features
- Month + agenda, month, agenda and week views; event details and multi-day/all-day events.
- Apple Account and app-specific password; shared calendar discovery and server-expanded recurrence.
- Calendar visibility, color overrides/reset, manual and automatic sync (1/5/15/30 minutes), last-sync status and encrypted offline cache.
- Solid Classic/Earth palettes, system/light/dark themes, corner options, optional animations, position/size lock, tray and startup controls.
- Send behind windows lowers the floating window. Native desktop anchoring, multiple instances and event editing are not implemented. Acrylic is intentionally disabled.

## Calendar subscriptions (Outlook / Microsoft 365 and other ICS feeds)
In Outlook on the web, open Settings > Calendar > Shared calendars > Publish a calendar, if your organization allows external publishing. Choose only the permitted detail level, publish, and copy the **ICS** link (not the HTML link). Anyone with the link may be able to read the shared calendar. Keep it private; do not publish work data against policy.

In Tempo, open Settings > Calendars > Calendar subscriptions (or use the tray menu), add a name and paste the ICS/webcal link. The link is masked and stored encrypted. Refresh is automatic every five minutes, when navigating to another month, or manually. Manage calendars controls color and visibility for iCloud and linked calendars together. Rename, refresh or remove subscriptions in Calendar subscriptions. Removing a link clears its locally stored events; disconnecting iCloud does not remove subscriptions.

This first read-only implementation supports ordinary timed and all-day events, common daily/weekly/monthly/yearly recurrence, EXDATE/RDATE, exceptions and cancellations, Windows time zones and selected common IANA mappings. Unsupported recurrence rules or time zones fail with a generic status and preserve the last successful cached snapshot. Custom VTIMEZONE definitions and less-common recurrence/zone formats are not fully implemented. The provider controls calendar history and publishing delay. Limits: eight feeds, 4 MiB per download, bounded redirects/recurrence and a four-month display cache; failed refreshes retain the last good snapshot. No Microsoft OAuth, write access or account password is needed.

## Data and privacy
Executable: `%LOCALAPPDATA%\Programs\Tempo\Tempo.exe`. Settings: `%LOCALAPPDATA%\Tempo\settings.txt`. Credentials (icloud.dat), calendar-cache.dat and calendar-preferences.dat use Windows DPAPI CurrentUser encryption. Disconnect iCloud to clear account/cache data. Subscription links, settings and cached events are DPAPI-encrypted in subscriptions.dat. Updates and uninstall retain local data; uninstall is not data erasure. Never share these files.

## Build
Run build.ps1 in Windows PowerShell with the Windows .NET Framework compiler. GitHub Actions packages Tempo-<version>.zip. Ordinary commits do not request builds. Release-request pushes and default manual dispatch build unpublished candidates; explicit publication requires acceptance. Use only one trigger per candidate. See PROJECT.md and CHANGELOG.md.

## Attribution
See LICENSE and LICENSE-Cubby.txt for original contributions and Cubby/Prysm Folder by Peteboii (MIT) attribution.

