# Changelog
Source milestones with separate owner acceptance and CI evidence.

## 0.4.1
Per-monitor DPI awareness, scaled widget painting, hit testing and resize handles; dialogs/settings adapt to monitor scale and available work area. Monitor-aware persisted bounds, recovery after topology or resolution changes, legacy settings retained. Expanded deterministic desktop/DPI checks. Candidate build and owner acceptance pending; no publication yet.

## 0.4.0
Desktop mode with verified shell icon-host z-order anchoring, best-effort Show desktop restoration and Explorer rediscovery without cross-process SetParent. Explicit floating fallback, persisted placement and normal bounds; intentional hide, modal and active-window safeguards. Calendar functionality unchanged. Add desktop placement regression checks and require them for promotion. [Candidate run 49966509033](https://github.com/Useful-Quiet/Tempo/actions/runs/49966509033) succeeded: Windows compilation, 11 infrastructure, 37 updater, 57 subscription, 27 desktop checks (132 total), verified ZIP/upload and guarded tag reservation. v0.4.0 points to 9bd17277910a1fb733c4e57af277ad89ee1f5d1e; artifact 17076596594, inner SHA-256 4e9052f64bf35b9302c77729957c6132397f556fbc96c4d9847e71e92bdc38f3. Owner reported all installed acceptance checks passed and explicitly approved publication. Published exact accepted package via [promotion run 49967899402](https://github.com/Useful-Quiet/Tempo/actions/runs/49967899402), successful without rebuild. Latest stable release 485790697, asset 893787047, 68012-byte ZIP with matching accepted SHA-256; exact lightweight tag independently verified.

## 0.3.0
Read-only HTTPS/webcal subscription links alongside iCloud, initially for published Microsoft 365/Outlook ICS calendars. Separate DPAPI-encrypted feed settings and event cache, multiple named feeds with independent status/refresh/remove, shared color and visibility, automatic five-minute refresh, last-good snapshot on failure. Bounded parser handles common recurrence, cancellations/exceptions, all-day and timezone conversion; unsupported rules/zones retain previous cache. No OAuth/writes or new credentials. Synthetic subscription regression harness added and required for promotion. Initial run 49943334856 compiled but existing updater fixture failed for patch-zero version. Corrected baseline and added non-null check; failed run package/tag skipped. [Retry 49943488598](https://github.com/Useful-Quiet/Tempo/actions/runs/49943488598) succeeded: 11 infrastructure, 37 updater, 57 subscription checks (105 total), verified ZIP/upload and guarded reservation. Tag v0.3.0 points to 7a00d1d67013d194341afef4ad20d5df868ac4aa; artifact 17065522672, inner SHA-256 1dff844ec0dfefc7a0c19c30d03a533d859c64a2fa67f15e33eafa8daec72484. Owner reported all installed acceptance checks passed and explicitly approved publication; Published exact accepted artifact without rebuild via [promotion run 49953192779](https://github.com/Useful-Quiet/Tempo/actions/runs/49953192779), successful. Latest stable release 485707393, asset 893431045, 65244-byte ZIP, accepted SHA-256 and exact tag independently verified.

## Repository migration — documentation/verification only

- Owner transferred Tempo to [Useful-Quiet/Tempo](https://github.com/Useful-Quiet/Tempo). Coordinator verified repository ID, pre-transfer source, historical release fingerprints and tag targets unchanged; legacy lookups redirect, latest stable 0.2.5 intact, both workflows active. Canonical documentation updated. No application source/version, build request, tag, release or settings/data change associated with the documentation update. Installed updater and destination build/publication checks remain required (step 12).

## 0.2.7
Final migration-validation release. Runtime version identifiers only, plus offline 0.2.6-to-0.2.7 metadata checks. No feature, installer, updater security or data changes. [Candidate run 49730403602](https://github.com/Useful-Quiet/Tempo/actions/runs/49730403602) passed compilation, 11 infrastructure and 36 updater checks, ZIP verification/upload and guarded reservation. Tag v0.2.7 points to 7ce081da90ddc46349ba2e065a1743dda97666d0. Artifact 16967218413, inner SHA-256 1d8655ce7c37cc08cdf556f679fdb0b3f78ae596dc235b95a907bb2ddc70b88a. Owner reported installed 0.2.7 and approved publication. Published exact accepted package via [promotion run 49731303141](https://github.com/Useful-Quiet/Tempo/actions/runs/49731303141) without rebuild. Latest stable release 484335822, 47390-byte ZIP with accepted digest; exact tag independently verified. Owner successfully used installed 0.2.6 updater to download/install/restart into published 0.2.7; explicitly confirmed version, retained iCloud/calendar data and settings, and latest-version check. Step 12 passed under approved recovery plan; 0.2.5 updater failure remains a manual-upgrade limitation. No additional migration validation release required.

## 0.2.6
Migration validation only. Version identifiers updated; fix per-request User-Agent and Accept headers to address repeated HTTP 403 in installed 0.2.5; unchanged updater identity/package verification, installer and user functionality. Guarded automatic version-tag reservation after successful compilation, checks, verified package and artifact upload; separate scoped permissions, no publication. Promotion checks explicit acceptance and exact successful workflow/reservation and artifact. Local 11 offline reservation tests and synthetic package match/tamper checks passed; Destination run 49728854569 passed infrastructure checks and compilation but rejected the version-specific 0.2.5 staging test fixture; package and tag reservation skipped. Fixture corrected to derive compiled version and cover 0.2.5-to-0.2.6 metadata; add nine request-construction assertions for consecutive requests. Owner's installed 0.2.5 update check repeatedly returned HTTP 403; both same-machine curl endpoints returned 200 with 58 requests remaining. Likely WebClient restricted-header consumption (Microsoft reference source), not confirmed by direct legacy WebClient comparison. Owner approved manual 0.2.6 recovery then 0.2.6-to-0.2.7 automatic-update validation. [Candidate retry 49729607498](https://github.com/Useful-Quiet/Tempo/actions/runs/49729607498) succeeded: compilation, 11 infrastructure and 34 updater checks, package verification/upload, guarded tag reservation. v0.2.6 lightweight tag matches source 35efde634fa43426981900d52eaf67acfb5334fb. Artifact 16966069767, inner package SHA-256 94f9009f09506b6e76f0d453a0a42866d9cca9eeb06b0e78fd36397b6d76f8cb. Owner installed 0.2.6; confirmed updater check works and all settings/calendar data preserved; explicitly approved publication and 0.2.7. Published exact accepted package via [promotion run 49730273830](https://github.com/Useful-Quiet/Tempo/actions/runs/49730273830), no rebuild. Latest stable release 484329971, 47391-byte ZIP, accepted digest matched, tag independently verified. Full newer-version upgrade still pending.

## 0.2.5
Migration compatibility only: immutable repository identity, authorized legacy/canonical release paths, offline updater regression checks, candidate-only release request and removal of redundant tag trigger. Initial CI run 31 compiled the application; test harness compilation failed on its source path. Corrected Windows path; CI run [32](https://github.com/dlee0864/Tempo/actions/runs/49495405832) passed compilation, all 23 regression checks and packaging; owner accepted installed candidate. Published exact accepted package via [promotion run 49715886961](https://github.com/dlee0864/Tempo/actions/runs/49715886961) after historical-tag HTTP 403 recovery. Tag v0.2.5 points to 4586412da0d3515629464abaf9faf1bc90361059; release ZIP SHA-256 a5c13bf9242554f9ab76e86c87b5c5a4b00566698d9bcca3bc646b28a2ddeafd, 47409 bytes. No rebuild; owner-created tag verified; explicit 404 and package digest checks added. No ownership transfer.

## 0.2.4
Solid-only appearance, migrate glass setting, retain dormant acrylic; optional dialog fades/calendar toggle transitions, preview spacing. Owner accepted appearance, animations, disable setting, preview label and preferences. Source 668e489; [CI run 30](https://github.com/dlee0864/Tempo/actions/runs/49440767740) compile/package/release jobs successful.

## 0.2.3
System DPI awareness, contrast/tint adjustments, calendar spacing, adaptive structured event details and preview label (321deb8/ec18a9c). Owner reported sharper rendering and improved layouts; glass tint ineffective and preview spacing needed correction.

## 0.2.2
Native acrylic fallback, themed sign-in/calendar/details, RGB/hex picker and reusable controls (4d71c58/31ec437/b260471/308d608). Owner accepted sign-in/picker/controls; glass and layout needed refinement. Intermediate CI failures prompted explicit build workflow.

## 0.2.1
Calendar visibility/colors/reset, event details, multi-day, encrypted cache/preferences, sync interval/status (6afae9e/2dd69f6/5eb6175). Owner reported functional checks successful; styling needed refinement.

## 0.2.0
Read-only CalDAV discovery/sync, encrypted credentials and async refresh (07f24cc/e386959). Owner confirmed shared calendars, colors, recurrence, auto sync and persistent login.

## 0.1.3
Embedded tray/executable icon and updater test (353810c/3e91ec1). Owner confirmed updater and tray.

## 0.1.2
Per-user installer/uninstaller, Start menu shortcut and verified GitHub updater (8d86097/6d9d4ce/57345be/0311e08).

## 0.1.1
Status footer isolation and Cubby-style settings card (aa03d50).

## 0.1.0
Initial calendar widget preview with fictional events before iCloud integration.

Earlier milestones based on commits and owner reports; historical CI and release assets not re-audited.
