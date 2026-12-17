# Tempo — Windows desktop calendar
Useful Quiet Windows 11 development-preview widget with read-only iCloud CalDAV synchronization and HTTPS iCalendar subscriptions. Desktop mode anchors the independent WinForms tool window in the Windows shell z-order; floating mode remains available.

## Install and update
Download a versioned ZIP from [GitHub Releases](https://github.com/Useful-Quiet/Tempo/releases), extract and run Tempo.exe for per-user installation. Check for updates in Tempo for subsequent releases. Updater verifies package size, GitHub SHA-256 digest and executable assembly version. Unsigned development previews may produce Windows trust warnings.

## Features
- Month + agenda, month, agenda and week views; event details and multi-day/all-day events. Settings > Widget > Layout and density (or the widget context menu) provides independent stacked, side-by-side and automatic arrangements for Month + agenda and standard/compact agenda rows. Side-by-side falls back to stacked at narrow dimensions; automatic uses side-by-side only when sufficiently wide and landscape. Existing widgets default to stacked and standard.
- Apple Account and app-specific password; shared calendar discovery and server-expanded recurrence.
- Calendar visibility, color overrides/reset, manual and automatic sync (1/5/15/30 minutes), last-sync status and encrypted offline cache.
- Solid Classic/Earth palettes, system/light/dark themes, corner options, optional animations, position/size lock, tray and startup controls.
- Desktop mode places Tempo just above the verified Explorer desktop icon host and below ordinary windows; it retries after shell restart and restores shell-hidden/minimized widgets only when the desktop is foreground. Floating mode preserves ordinary window behavior. Switch modes under Settings > Widget or widget context menu > Placement. Hide widget is intentional and restored from saved state; reveal it from the single tray icon. Placement and normal bounds persist. Per-monitor DPI scaling and monitor-aware bounds recovery are included in 0.4.1; mixed-display behavior requires installed validation. Multiple independently named widgets share one Tempo process and calendar connections; right-click a widget or use the tray icon to create, rename, show, hide or remove widgets (up to twelve). Select calendars independently in each widget's calendar settings; colors and provider settings are shared. Event editing is not implemented. Acrylic is intentionally disabled.
- Desktop mode uses shell-aware top-level z-order rather than cross-process SetParent; it never changes Explorer or other windows. If the host is unavailable or placement fails, Tempo stays independent. Win+D and Explorer recovery depend on the shell implementation and must be tested on supported Windows versions.

## Calendar subscriptions (Outlook / Microsoft 365 and other ICS feeds)
In Outlook on the web, open Settings > Calendar > Shared calendars > Publish a calendar, if your organization allows external publishing. Choose only the permitted detail level, publish, and copy the **ICS** link (not the HTML link). Anyone with the link may be able to read the shared calendar. Keep it private; do not publish work data against policy.

In Tempo, open Settings > Calendars > Calendar subscriptions (or use the widget context menu), add a name and paste the ICS/webcal link. The link is masked and stored encrypted. Refresh is automatic every five minutes, when navigating outside the current shared request horizon, or manually. Manage calendars controls per-widget visibility and shared color for iCloud and linked calendars together. Rename, refresh or remove subscriptions in Calendar subscriptions. Removing a link clears its locally stored events; disconnecting iCloud does not remove subscriptions.

This first read-only implementation supports ordinary timed and all-day events, common daily/weekly/monthly/yearly recurrence, EXDATE/RDATE, exceptions and cancellations, Windows time zones and selected common IANA mappings. Unsupported recurrence rules or time zones fail with a generic status and preserve the last successful cached snapshot. Custom VTIMEZONE definitions and less-common recurrence/zone formats are not fully implemented. The provider controls calendar history and publishing delay. Limits: eight feeds, 4 MiB per download, bounded redirects/recurrence and a shared display cache spanning the widgets’ requested four-month horizons (existing response and recurrence limits apply); failed refreshes retain the last good snapshot. No Microsoft OAuth, write access or account password is needed.

## Data and privacy
Executable: `%LOCALAPPDATA%\Programs\Tempo\Tempo.exe`. Widget settings: `%LOCALAPPDATA%\Tempo\widgets.dat` (DPAPI CurrentUser); legacy settings.txt is imported once and retained unchanged. Credentials (icloud.dat), calendar-cache.dat and calendar-preferences.dat use Windows DPAPI CurrentUser encryption. Disconnect iCloud to clear account/cache data. Subscription links, settings and cached events are DPAPI-encrypted in subscriptions.dat. Updates and uninstall retain local data; uninstall is not data erasure. Never share these files.

## Build
Run build.ps1 in Windows PowerShell with the Windows .NET Framework compiler. GitHub Actions packages Tempo-<version>.zip; versioned candidate artifacts are named Tempo-<version>-Windows and Tempo-<version>-release-package (the latter is the sole promotion source). Ordinary commits do not request builds. Release-request pushes and default manual dispatch build unpublished candidates; explicit publication requires acceptance. Use only one trigger per candidate. See PROJECT.md and CHANGELOG.md.

## Attribution
See LICENSE and LICENSE-Cubby.txt for original contributions and Cubby/Prysm Folder by Peteboii (MIT) attribution.

