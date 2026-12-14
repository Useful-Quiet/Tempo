# Tempo 0.1.0 — development preview

Independent Windows 11 calendar widget inspired by Cubby 0.5.3. All events are fictional examples. No real iCloud connection yet.

## GitHub builds
Open Actions, select Build Tempo, then download the Tempo-Windows artifact from a successful run. Extract both ZIP layers and launch Tempo.exe. Builds are not automatically published as public releases.

## Local build
Run build.ps1 with Windows PowerShell. Requires the Windows .NET Framework compiler.

## Try it
Drag the title bar, resize from edges or corners, click dates and navigate months, scroll the agenda. Use the ellipsis or tray menu to switch views, themes, palette, opacity, corners, position locking or hide/show. Settings are stored independently in %LOCALAPPDATA%\Tempo\settings.txt.

See-through currently uses whole-window opacity, not acrylic. Send behind windows lowers the normal tool window, not a true desktop-layer widget. Windows desktop behavior requires manual testing. iCloud integration, multiple instances, installer and updater are future milestones.

## Attribution
Visual conventions adapted from Cubby 0.5.3, which derives from Prysm Folder by Peteboii (MIT). See LICENSE-Cubby.txt.
