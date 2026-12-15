# Tempo — current project context

## 0.2.5 migration candidate
Authorized paths: dlee0864/Tempo and Useful-Quiet/Tempo; immutable repository ID 1495896171. Candidate updater resolves identity by ID and validates exact authorized asset paths; existing verification and installer retained. Offline updater regression harness added; Initial CI run 31 compiled the application but the regression compiler could not locate the test source because of forward-slash path handling. Corrected the Windows test path; retry CI and owner acceptance pending. Candidate release-request push builds without publication; tag trigger removed. 0.3.0 deferred until migration complete. No transfer authorized. Historical links retained; public README release link uses immutable repository ID redirect. Full release asset inventory and destination organization policy still pending.

## Baseline and evidence
- Source 0.2.4, application commit [668e489](https://github.com/dlee0864/Tempo/commit/668e489cd80a22c87aa59726b37bf2ad7f0075c6); subsequent documentation commits do not change version.
- CI [run 30](https://github.com/dlee0864/Tempo/actions/runs/49440767740): compile, package, artifact upload and release jobs successful. Release step can skip existing tag; live release asset metadata not independently retrieved.
- Installed acceptance: owner reported 0.2.4 solid appearance, Manage Calendars animations, animation disable, preview label and retained preferences working. Not a full regression run.
- Historical acceptance: 0.1.3 updater/tray; 0.2.0 connection, shared calendars, colors, recurrence, auto sync, persistent login; 0.2.1 visibility/colors/reset, details, multi-day, interval/status, cache and error handling. 0.2.2/0.2.3 glass tint and light-wallpaper readability failed; 0.2.3 calendar/details improved; 0.2.4 solid-only direction accepted.

## Architecture and decisions
.NET Framework WinForms, single-instance mutex, custom GDI UI (Tempo.cs). ICloud.cs read-only CalDAV discovery and bounded server expansion; parser handles dates, duration and timezone conversion with fallback. CloudStore.cs DPAPI-encrypted snapshots/preferences; credentials also DPAPI CurrentUser. Installer.cs per-user installation/startup/uninstall retaining data, executable replacement with previous backup. GitHubUpdater.cs uses dlee0864/Tempo latest release, Tempo-<version>.zip, size/digest/assembly version verification. DpiSupport.cs system DPI awareness only. AcrylicSurface.cs dormant. Send behind windows uses SetWindowPos, not native desktop anchoring.
Solid matte surfaces, Classic/Earth palettes, custom headers, optional subtle animations. Settings popup closes immediately; calendar toggles animate, custom-painted settings toggles do not. Defer glass until shared renderer validated on light/dark wallpapers and explicitly approved. Preserve credentials, cache, settings, release URLs and upstream attribution.

## Next development
- Proposed 0.3.0: native desktop anchoring, Win+D visibility, Explorer restart recovery, desktop interaction, saved position and floating fallback. No Explorer restarts or interference with icons/Cubby. Confirm scope before implementation; installed Windows acceptance required.
- 0.3.1 multi-monitor/DPI; 0.4.0 multiple instances; 0.4.1 layouts; 0.5.0 event editing; future shared acrylic; 1.0 stable after validation.
- CI backlog: synthetic offline regression harness for CalDAV parser (folded lines, all-day/duration/cancellations, UTC/TZID, expanded recurrence), preference migration and cache serialization/DPAPI with isolated temporary data, updater metadata/digest/version rejection, package contents. Never use real credentials/events. Add Windows manual smoke checks for shell/Win+D/Explorer recovery, scaling, interaction and persistence. Gate publication on applicable checks.
- Release backlog: remove redundant tag build trigger in approved development cycle; aim for one explicit candidate build and separate promotion of same verified artifact after acceptance, without recompilation. Current release-request push auto-publishes; manual dispatch defaults to nonpublication. Never combine triggers. No explicit automated test step currently.

Read AGENTS.md and shared standards at each cycle. Documentation-only changes never touch release-request.txt or assembly version.
