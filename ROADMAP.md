# Tempo roadmap

Versions beyond the published release are provisional; roadmap entries are not scope approval. See [PROJECT.md](PROJECT.md) and [STATUS.json](STATUS.json) for the current checkpoint.

## In development
**0.5.0 — Multiple independent widgets** ([#1](https://github.com/Useful-Quiet/Tempo/issues/1)); [scope and acceptance criteria](docs/scope/0.5.0.md), explicitly owner-approved 2026-12-16 Central. Verified candidate [run 49973956123](https://github.com/Useful-Quiet/Tempo/actions/runs/49973956123); owner reported installed checks passed with brief shell-recovery flash; owner explicitly approved publication with limitation; exact-artifact promotion requested.

## Up next
None approved.

## Planned
1. **0.6.0 — Configurable widget layouts** ([#2](https://github.com/Useful-Quiet/Tempo/issues/2)).
## Backlog
- Calendar/provider refinements as needed; explicitly authorized event editing only, shared acrylic after rendering validation, and stable 1.0 after validation. Microsoft 365 authenticated access deferred unless needed and permitted; no work calendar write access planned.

### Cross-cutting quality
- [#3](https://github.com/Useful-Quiet/Tempo/issues/3): expand automated CalDAV/parser, recurrence/timezone, preference migration and encrypted cache regression coverage using synthetic fixtures, plus continued manual shell and display acceptance.
- Maintain single explicit candidate trigger, immutable tags, exact-artifact promotion and owner acceptance. No builds for documentation alone.

## Completed
- 0.2.x: iCloud/calendar foundation, solid appearance, updater and repository migration validation.
- 0.3.0: read-only ICS calendar subscriptions including published Microsoft 365/Outlook links where permitted.
- 0.4.0: shell-aware desktop positioning, Show Desktop and Explorer recovery with floating fallback.
- 0.4.1: mixed-DPI and multi-monitor compatibility, adaptive dialogs and recoverable monitor-aware geometry. Accepted and published.
