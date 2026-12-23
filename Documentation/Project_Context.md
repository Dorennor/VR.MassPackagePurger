# Mass Package Purger — project context

Own rework of Bulk Crap Uninstaller (БЦУ = BCU) on .NET 10 WPF + WPF-UI. It started on BCU's own core, which was rewritten step by step (Legacy_Plan.md, done 2026-12-22).
Name (user 2026-12-18, thought up with a friend): **Mass Package Purger** — the full name everywhere (title, About,
Help, README, NOTICE, restore point, BCU file notices); Dorennor only as the author (Authors, copyright, About). The
abbreviation MPP only where BCUR was (console `MPP-console.exe`); projects, solution and folders `VR.MassPackagePurger.*`.
Exe `MassPackagePurger.exe` (shortcuts on the desktop / in Start must read "MassPackagePurger" — a future installer
names them so); file description = the full name. Earlier names: "VR Bulk Uninstaller", "BCU Reforged", "Dorennor's
Leftovers Uninstaller" (DLU: `VR.DLUninstaller.*`, `DLUninstaller.exe`, `DLU-console.exe`; until 2026-12-18).
Versions (user 2026-12-18): bump properly from now on — 0.2.0 = this rename + the UI speed work; minor for features or
renames, patch for fixes.
Licence of our code: Apache-2.0 like BCU (root LICENSE). GitHub repo `Dorennor/VR.MassPackagePurger`, public since
2026-12-17 (was `VR.BulkUninstaller`, then `VR.DLUninstaller`); local folder `D:\Documents\My Projects\VR.MassPackagePurger`. Icon: the MPP cubes (user design, SVG in tools/IconGen/Svg, light + dark variant; *.Small.svg for <= 64 px: the same design bigger; user: letters must stay cubes, keep the top glyph): title bar by app theme, taskbar by the Windows taskbar theme (Helpers/ThemedAppIcon), every exe file (app, console, all helpers) has the dark one since 0.2.15 (user, 2026-12-22). The first icon (apps falling into a bin) is gone. User decisions 2026-12-17: personal test rework for now,
always credit the original (About, Help → Credits, NOTICE, README, headers of changed BCU files); later maybe a proper
fork of BCU + upstream PRs in a separate repo (following the author's docs/standards/icons there).

## Current status and next steps (resume here)

**Resume here (2026-12-23, 0.6.4).** No BCU project is left; the code is ours, by theme (README "Solution layout"). The smarter
leftover analysis (Plan.md stage 3b), in-app updates and the value-by-value settings reading are built; the user tested uninstalls many
times (2026-12-22). Left, only if the user wants it: learned weights for the leftover ratings.

Leftover search, how it decides (0.3.0). Rule: nothing gets lost; a weak match is rated lower with its reason, never dropped. No word lists.
- **The app's own word** (`Places/`, read before the uninstall): Unity `app.info`, Unreal project, Electron / Squirrel, Inno log, Windows
  Installer components, company and product of the programs, signer, install time. For games also the Ludusavi list (`Saves/`).
- **Owners** (`Search/AppOwners`): every item is compared with all installed apps. Another app's item is "unlikely, belongs to X"; a place
  two apps name stays unlikely whatever else fits. Versions of one app are told apart by number.
- **Names** (`Scoring/NameKey`, `NumberedName`): only letters and digits count; short names need a second sign; rare words weigh more.
- **Programs** (`Places/ProgramNames`, 0.5.0): a data folder with the name of one of the app's .exe files (`Link2EA` of the EA app) is offered as "unsure",
  not ticked; in the orphan search it belongs to that app. An app that names no folder is known by the folder of its uninstaller when
  a program there has the same name (`LGHUB\lghub.exe`).
- **Engines** (`Search/EngineFolders`, 0.5.0): `Godot\app_userdata` and `RenPy` hold a folder per game, rated as if it were in AppData itself.
- Two entries of one app (setup program and its package) don't protect each other's folders (`AppOwners.IsSame`).
- **Saves** are a group of their own, never ticked by default or by "Check likely"; the console never removes them.
- **Compared with 0.2.20** (`SearchComparisonTests`, 71 real apps and 800 Steam games as fake folders; results of the old search in the
  `.tsv` files): rated sure 101 -> 132 of 140 places of apps, 418 -> 837 of 1007 places of games; wrongly sure 8 -> 0 and 19 -> 2.
  Limits: the games have no publisher, and their engine files are made up from the known places.
- PCGamingWiki is not asked directly: the Ludusavi list had every installed game of the user (31 of 31).

Languages: a new text goes into `Strings.resx` and all 22 `Strings.<code>.resx`, a change in the help into all 23
`UI/Help/Help.<code>.html`; `TranslationTests` fails when a text, a placeholder or a part of a help page is missing. No native
speaker has checked the translations yet, except Ukrainian. Arabic windows are mirrored (`WindowDirection`); names, paths and
sizes stay left to right (style `CellText`).

How it is tested: unit tests, tests with fakes, a scan compared with an older version (`tools/ScanSnapshot.ps1`), and
`tools/TestUninstall.ps1`: real uninstalls of our own test app (Inno, NSIS, MSI; portable compilers must be in PATH), also on GitHub
(`uninstall.yml`, started by hand only: no workflow runs on push, user 2026-12-22). Never tested for real: Windows Update and Oculus uninstalls.

Installer: `installer\Build-Installer.ps1` publishes the app and builds `dist\MassPackagePurgerSetup-<version>.exe` (Inno Setup, .NET
included). Settings.json, Backups and Logs stay on update and uninstall. First GitHub release: v0.2.16 (2026-12-22); releases only
when the user asks.

In-app updates (`Services/Updates`, `UpdateViewModel`): at start (setting, on by default) GitHub's `releases/latest` is asked; a newer one shows a
button in the header. A click asks, downloads `MassPackagePurgerSetup-<version>.exe` to `Cache\Updates`, compares it with the SHA-256 GitHub gives
(no checksum = refused), closes the app and runs the installer with `/SILENT /UPDATE=1 /DIR=<this folder>`, which starts the app again (`[Run]`,
`IsUpdate`). Not while a dialog is open. A copy without `unins000.exe` only opens the release page. So every release needs the tag `v<version>`
and an installer with exactly that name.

`Settings.json`: a value that can't be read gets its default, the rest stays (`SettingsReader`); the file as it was is kept as `Settings.old.json`.

Since 0.6.0 (2026-12-23):
- Deleting files goes through `FileDeletion` (IFileOperation, `Common/VR.MassPackagePurger.Native/Shell`), not the VB `FileSystem` class: that one deletes
  permanently without a word when the Recycle Bin can't take an item. `Recycle` stops such an item in `DeletionSink`; it is deleted only
  after the user confirms. `RecycleBin.CanHold` foresees it for the badge in the list. The console never deletes permanently.
- A leftover counts as removed only when it no longer exists.
- Every step of the uninstall window runs through `ContinueAsync`: an error ends in the summary, because the window can't be closed while it works.
- `App.OnStartup` starts the scan before the window is built. MSI components are read by 4 workers: 24 were slower.
- `CheckedApps` restores checks after a scan, by full identity only (key, name, source, folder, uninstall command, no twins). Never by position.
- Main window: the menu is moved into the title bar while it fits (`MainWindow.Header.cs`; name and version are in the taskbar and About). The selection
  bar under the list is always there, so rows never move when the first check is set or the last one removed. Exact size and date bounds show for "Custom" only.
- Window edges are 24 px; dates are written by `DateFormatter`, sizes by `SizeFormatter` (units per language, `Size_Units`).
- `History.json` next to the exe: one entry per run of the uninstall window (not simulations, not the console).

Versions:
- 0.6.4: windows of an uninstall open on the monitor of the main program (`Native/Screens`, `WindowFit.FollowMainProgram`); hidden ones no longer show on the next monitor.
- 0.6.3: the fast wheel also in the startup and leftover lists.
- 0.6.2: the app list follows a fast mouse wheel (`FastWheel`, `WheelSpeed`); slow scrolling is as before.
- 0.6.1: Store apps have their own icons (all logo scales, external packages); our helpers no longer give an app their icon.
- 0.6.0: a warning before anything is deleted permanently, uninstall history, checks kept after a rescan, faster start, new main window layout, treemap shown by default.
- 0.5.0: leftovers named after the app's programs or kept by the Godot and Ren'Py engines are found; a "Launcher" of another publisher is no longer offered as "unsure". Windows Installer records of products installed for all users are found.
- 0.4.0: updates from inside the app; one unreadable value no longer resets all settings.
- 0.3.2: a publisher key left empty is offered like the folders; "No" in an Inno uninstaller counts as skipped and is not asked again. The orphan search rates a data folder with files as unlikely when an installed app keeps data in it or a folder inside has its name (`GOG Sp. z o.o\GOG GALAXY`); empty folders stay likely.
- 0.3.1: the operation menus are off only while the list loads, no longer until an app is selected; their items show what needs a selection.
- 0.3.0: smarter leftover search (above), more places (file types, context menus, tasks in folders, empty publisher folders), game saves as their own group, "Check likely" and "Check everything".
- 0.2.20: the stricter leftover names of 0.2.19 are taken back (user: they could cost real finds); the search is the one of 0.2.18 until the smarter analysis (Plan.md stage 3).
- 0.2.19 (never released): late Windows updates no longer move the list under the mouse (likely how a wrong app got ticked and uninstalled); every confirmed app is logged; "check all" skips unlikely leftovers; rating at the left of a leftover; icon on the setup window.
- 0.2.18: Windows tweaks and updates without a date no longer show the date of our own helper programs.
- 0.2.17: no more floods of caught exceptions in the debugger (unsigned programs, hidden parts of Windows, the column header).
- 0.2.16: the help page in all 23 languages.
- 0.2.15: the interface in all 23 languages of BCU (list in `AppLanguageInfo`); every exe file has the MPP icon.
- 0.2.14: documentation, credits and licences match what is really in the program; licence texts of the libraries are shipped.
- 0.2.13: our own projects in `App/`, sorted by theme inside (`Main` for the main window); the namespace follows the folder. The install
  date of an app without one comes from its uninstaller again (it was the folder's since 0.2.9).
- 0.2.12: one log, `Logs\MassPackagePurger.log`, for the app, the console and the helpers (over 2 MB it becomes `.old.log`).
- 0.2.11: shared tools rewritten in `Common`; no BCU project and no Windows Forms are left.
- 0.2.10: uninstalling (`Uninstall`). 0.2.9: app scan (`Apps/*`). 0.2.8: leftovers. 0.2.7: autostart. 0.2.6: uninstall lists.
- 0.2.9 also: the click-through helper could take another program for the uninstaller (a process id used again by Windows), hang and end
  that program; only processes younger than their parent count as children now (`ProcessTree`). Its window opens at the right edge
  (user, 2026-12-22: the uninstaller's own window in the middle must stay visible).
- 0.2.5: all Windows calls in `Common/VR.MassPackagePurger.Native` (CsWin32); MPP-console accepts "y" piped from PowerShell with a byte
  order mark.
- 0.2.4: no BCU windows left; errors go to the status bar (`IProblemLog`) instead of message boxes.
- 0.2.3: loud MSI uninstalls really remove the app (`/X`), and an MSI that is still installed never counts as removed.
- 0.2.2: leftover search no longer offers things of an installed app with a longer name.
- 0.2.1: an NSIS uninstall that removed nothing is no longer "completed"; quiet or loud is respected per app; Script tweaks really
  change settings (BCU opened keys read-only).

The design brief for the UI designer friend is in Documentation/DesignBrief/.

UI smoothness (user, 2026-12-17; first pass 2026-12-18): the big stalls came from groups (on by default since 2026-12-18):
WPF-UI's DataGrid template turns CanContentScroll off while grouping, which killed virtualization (a row for every
app, 0.4-1.4 s per filter/sort/groups toggle). Fixed by setting ScrollViewer.CanContentScroll on AppGrid: now 20-70 ms.
Second pass: column virtualization (20 of 27 columns are hidden, their cells were built anyway); star columns no longer
squash all columns when many are shown (ColumnLayout.Fit: fixed stand-in widths + sideways scroll). Release build, all
actions now <= 70 ms (advanced filtering ~60 ms: WPF-UI ComboBoxes of the list editor). Measure with UIA + WM_NULL polling.
- Icon: good enough for now (user 2026-12-18), more work on it later.
- UI restyling: another friend of the user works on the visuals. Keep the UI easy to restyle: colours/brushes, sizes and
  styles in resource dictionaries (no hard-coded colours in views), logic out of code-behind, views built from styled
  controls so a purely visual change touches XAML resources only.
- Later (user 2026-12-18), probably after the legacy rework: (a) redesign the About window: a proper layout with
  controls (not a message box), and the licences of every library we use or will use (kept in step with NuGet
  references); (b) installers + GitHub releases, and in-app updates like BCU has (look at how BCU does it, or our own):
  notice when a newer release is on GitHub, update the installed app in place and keep the settings — consider moving
  settings/lists/logs out of the exe folder (e.g. %AppData%\MassPackagePurger) so an update can't touch them.
- Lost on 2026-12-17 by the restructure (my mistake): the user's dev Settings.json/Default.bcul/Logs that lived in the
  old bin folder. App data next to the exe in bin is fragile — never delete bin folders without saving them first.

BCU parity: Documentation/BCU_Features.md has no open items (GUI parity, BCU-console twin, extra columns, help pages).
Unverified by me (no input injection into the elevated app): progress-page row actions, sleep countdown, leftover
menu/export, real drag-drop, treemap clicks, CLI uninstall /N with a matching list.
DECIDED: the app stays requireAdministrator. Running unelevated was tried: BCU helpers need elevation and the scan hangs
on an error dialog. Side effect: G HUB tilt-wheel does not reach elevated windows, so the list has a wide horizontal
scroll bar with arrow buttons instead.

User rules for this project:
- No caches that can show stale data — every scan shows the real installed state (BCU InfoCache stays off).
- Files rewritten or changed from BCU keep the notice in their header; Documentation/BCU_Origin.md says what became of each part.
- A library that is added or removed is added to or removed from NOTICE, README, About (both languages) and
  Licenses/Third-Party-Licences.txt in the same commit.
- Do not uninstall/delete anything on the user's PC while developing; the user tests real uninstalls.
- Side by side with the installed original BCU 6.3 (D:\Programs\BCUninstaller): nothing shared (own names, own folder,
  no associations).

Scan speed (measured on the user's PC, 24 cores, ~660 entries; `Logs\MassPackagePurger.log` next to the exe has `[Timing]`
lines per step and source): BCU scan ≈ 5.4 s (was ≈ 9.9 s) after the MSI lookup from Installer registry
data, parallel merge scoring and the NSIS byte search; Windows updates load separately and join the list later.

Small known issues: size units stay MB/GB in Ukrainian.

Working notes: strings live in App/VR.MassPackagePurger.ViewModels/Resources/Strings(.uk).resx (XAML `{helpers:Tr Key}`, code
`Loc.Get/Format`); column layout keys = attached `helpers:ColumnLayout.Key`. Screenshots for checks: copy the output
folder to a temp folder with `{"SetupDone": true}` Settings.json, run it there, CopyFromScreen. Close only the app
instance you started.

## Build & layout

```
dotnet build VR.MassPackagePurger.slnx -p:EnforceCodeStyleInBuild=true
dotnet test VR.MassPackagePurger.slnx
```

- Code rewritten from BCU (base upstream 30da6093, v6.3) says so in its header; see Documentation/BCU_Origin.md.
- `Common/VR.MassPackagePurger.Common` — ports to the outside world with their Windows adapters (processes) and the
  small shared tools (commands, paths, registry keys, texts), used by all. New code starts processes through `IProcessRunner`, never `Process.Start`.
- `Common/VR.MassPackagePurger.Logging` — the log. Services get `ILogger<T>` injected; static classes and data objects use `AppLog.For(typeof(X))`.
  A failed part of a scan or search goes to `LogSkippedPart`, which also shows it to the user.
- `App/VR.MassPackagePurger.Models` → `Interfaces` → `Services` → `ViewModels` (WPF library: ICollectionView grouping, brushes,
  WPF-UI symbols) → `UI` (WinExe "Mass Package Purger", self-contained win-x64, NOT single-file: the program finds its helper
  exes next to itself). The UI project references the helper exe projects so they are built and copied next to it,
  plus `App/VR.MassPackagePurger.Cli` (MPP-console.exe). Models reference `Apps` (InstalledApp wraps its AppEntry).
- `Tests/VR.MassPackagePurger.Tests` — NUnit unit tests of our code; references Services, ViewModels and Cli.
- `Tests/VR.MassPackagePurger.Integration.Tests` — NUnit tests pinning existing behaviour (theme projects, helper libraries) with
  temp-folder fixtures and fakes; no real uninstalls (user 2026-12-18: keep them in this separate project).
- `Helpers/<name>/` — a helper split into a library (our conventions, testable) + a `.Host` exe (BCU file name).
- Root Directory.Build.props holds TFM/version for all projects; `Helpers/Helper.props` those of the console helpers.
- Release manifest = requireAdministrator.


## Source project: BCU

- Repo: https://github.com/BCUninstaller/Bulk-Crap-Uninstaller
- License: Apache-2.0 — reuse/modify allowed; keep NOTICE + copyright (Marcin Szeniak), mark modified files.
- Stack: C#, `net8.0-windows10.0.18362.0` (source/Directory.Build.props), WinForms + ObjectListView.
- Activity: v6.3 on 2026-09-07; essentially one maintainer.
- Projects under `source/`:
  - `UninstallTools` — core (app discovery, uninstall, junk search). Deps: System.Management, TaskScheduler, Microsoft.VisualBasic.
  - Helpers: `SteamHelper`, `StoreAppHelper`, `ScriptHelper`, `WinUpdateHelper`, `OculusHelper`, `UniversalUninstaller`, `UninstallerAutomatizer`, `KlocTools`.
  - UI: `BulkCrapUninstaller` (WinForms), `ObjectListView`, `SimpleTreeMap`.
  - `BCU-console` — proves the core runs without the WinForms UI.

### How BCU finds apps (`UninstallTools/Factory`)
Registry (Uninstall keys), StoreApp, Steam, Chocolatey, Scoop, Oculus, WindowsFeature, WindowsUpdate,
Script, Directory (orphan folders in Program Files without registry entry). `PredefinedFactory` is empty.
`InfoAdders/` fill missing info: quiet uninstall strings (MSI/NSIS/Inno), install location, icons, certificates, size, 64-bit, etc.

### How BCU finds leftovers (`UninstallTools/Junk`)
Ours works the same way with the same values (`Leftovers/VR.MassPackagePurger.Leftovers`, `Scoring/Scores.cs`); names below are BCU's.
No database — pure heuristics by name / publisher / paths.
- Drive: InstallLocation, UninstallerLocation, CommonDrive (Program Files, AppData, ProgramData), Prefetch, WER, SpecificUninstallerKind.
- Registry: SoftwareRegKey, UninstallerKey, COM, FirewallRule, EventLog, AppCompatFlag, UserAssist, Tracing, DebugTracing,
  HeapLeakDetection, AudioPolicyConfig, InstallerFolders, RegisteredApplications.
- Misc: Shortcuts, Startup.
- Scoring (`Junk/Confidence/ConfidenceRecords.cs`), summed → Good / Questionable / Bad:
  IsUninstallerRegistryKey +20, CompanyNameMatch +4, AllSubdirsMatched +4, ExplicitConnection +4, IsEmptyFolder +4,
  ProductNamePerfectMatch +2, FolderHasNoSubdirectories +2, FilesArePresent 0, DirectlyInsideKnownFolder -1,
  CompanyNameDidNotMatch -2, ItemNameEqualsCompanyName -2, ProductNameDodgyMatch -2, ManyFilesArePresent -2,
  UsedBySimilarNamedApp -2, QuestionableDirectoryName -3, ExecutablesArePresent -4, ProgramNameIsStillUsed -4,
  PublisherIsStillUsed -4, DirectoryStillUsed -7, IsStoreApp -10.
- Weakness: it never knows what the installer actually created, so it guesses → misses folders with unrelated names, false hits on similar names.

No public leftovers DB exists to plug in (Revo's is proprietary; winget manifests have no file lists).

## Problems with BCU the user has (to fix in our tool)

Full analysis with root causes and fixes: Analysis.md. Short list:

1. Checkboxes in the main list randomly don't toggle / "No uninstallers selected" (upstream #468, #781, #976; author can't reproduce, suspects .NET 5/6 regression in ObjectListView). User (Dorennor) commented on #468.
2. No full-ignore list for sensitive folders. BCU once offered a Fallout 4 folder inside Vortex's AppData → modpack damaged. Upstream #348 (exclude scan paths) open; #758 (shared Blender settings deleted).
3. Weak leftover search: looks name-only, ignores publisher/dev parent folders, deletes folder contents but leaves the empty folder.
4. Steam helper hangs forever if Steam wasn't running before uninstall.
5. Left filter panel inconvenient; wants more filters.
6. Ancient UI; wants modern design with themes.
7. Install date sorting/values broken (e.g. Discord shows 12/29/2026 on 2026-12-15).
8. Always reopens windowed regardless of how it was closed/minimized. Plus many minor QOL issues.
9. Leftover algorithm should use all metadata (publisher, developer, …). Missed: `AppData\LocalLow\semiwork\Repo` (R.E.P.O.), `AppData\LocalLow\BulwarkStudios\Ixion` (Ixion). Revo does this better but is paid-with-renewals and has worse UI.

## Code findings (BCU source, cloned 2026-12-15; about BCU, not about our code)

- `ConfidenceGenerators.MatchStringToProductName`: names with length <= 4 are never matched (`lowestLength <= 4 → -1`) → `Repo` can never match. Only `_` is normalized; dots/spaces/CamelCase not ("R.E.P.O." ≠ "repo").
- Company match: `Publisher.Contains(parentDirName)` → "Bulwark Studios" does not contain "BulwarkStudios". No publisher at all for Steam games (`SteamFactory` sets only DisplayName).
- `CommonDriveJunkScanner`: scans JunkSearchDirs (AppData, LocalAppData, LocalLow, ProgramData, VirtualStore, Program Files) only 3 levels deep (level 0..2). Parent company folder (e.g. `BulwarkStudios`) is never proposed after its only child is removed → empty folders remain.
- Leftovers are searched only for apps present in the list at uninstall time. App removed via Steam/elsewhere → nothing finds its AppData later (only Program Files orphans via DirectoryFactory).
- **Correction (user always uninstalls via БЦУ):** `AppUninstaller.cs` ~l.251 searches leftovers only for tasks with status Completed / Invalid / Skipped-with-regkey-gone. When the Steam helper hangs and the user cancels, the task is Failed/Canceled → leftover search is silently skipped for that game. Problems 4 and 9 are linked. Ixion would otherwise score +2 (ProductNamePerfectMatch, level 1) = Good; Repo is lost anyway (4-char rule).
- Steam requirement (user): tool must start Steam itself and then uninstall reliably — never require pre-starting Steam.
- `RegistryFactory.GetInstallDate`: parses YYYYMMDD, on failure retries YYYYDDMM with no sanity check. Discord (Squirrel) writes `InstallDate=20262912` (Squirrel bug, `yyyymmdd` with minutes) → BCU shows 2026-12-29 (future).
- `SteamHelper/SteamUninstaller.LoudUninstall`: starts `steam.exe steam://uninstall/<id>` and loops `while (File.Exists(manifest))` with no timeout. Cold-started Steam often drops the URL → infinite wait. Quiet mode kills Steam and deletes folders directly.
- `SettingTools`: saves `WindowState`; if it was Minimized at close it is ignored on restore → Normal.
- `QuestionableDirectoryNames`: install, settings, config, configuration, users, data. Known/system folders list hardcoded in `UninstallToolsGlobalConfig`.

## Alternatives checked (2026-12-15)

See Analysis.md. Acceptable licensing: Uninstalr (freeware, Pro $39 one-time, lifetime updates), HiBit (free, no ads),
Geek Uninstaller free / Uninstall Tool $24.95 lifetime. Revo, Total Uninstall, Soft Organizer = perpetual use but only 1 year of updates. IObit/Advanced Uninstaller excluded (ads/bundles).
