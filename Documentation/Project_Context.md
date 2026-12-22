# Mass Package Purger — project context

Own rework of Bulk Crap Uninstaller (БЦУ = BCU) on .NET 10 WPF + WPF-UI, built on BCU's own core.
Name (user 2026-12-18, thought up with a friend): **Mass Package Purger** — the full name everywhere (title, About,
Help, README, NOTICE, restore point, BCU file notices); Dorennor only as the author (Authors, copyright, About). The
abbreviation MPP only where BCUR was (console `MPP-console.exe`); projects, solution and folders `VR.MassPackagePurger.*`.
Exe `MassPackagePurger.exe` (shortcuts on the desktop / in Start must read "MassPackagePurger" — a future installer
names them so); file description = the full name. Earlier names: "VR Bulk Uninstaller", "BCU Reforged", "Dorennor's
Leftovers Uninstaller" (DLU: `VR.DLUninstaller.*`, `DLUninstaller.exe`, `DLU-console.exe`; until 2026-12-18).
Versions (user 2026-12-18): bump properly from now on — 0.2.0 = this rename + the UI speed work; minor for features or
renames, patch for fixes.
Licence of our code: Apache-2.0 like BCU (root LICENSE). GitHub repo `Dorennor/VR.MassPackagePurger`, public since
2026-12-17 (was `VR.BulkUninstaller`, then `VR.DLUninstaller`); local folder `D:\Documents\My Projects\VR.MassPackagePurger`. Icon (user pick 2026-12-17, concept "I"): dark rounded plate with a blue rim, apps falling into an open bin, sparkles and orange leftover crumbs; drawn by tools/IconGen/IconArt.cs (concepts A-I in its git history). Trying since 2026-12-18 (user design, SVG in tools/IconGen/Svg, light + dark variant; *.Small.svg for <= 64 px: the same design bigger: thicker frame, bigger glyph on the top edge, bigger MPP cubes; user: letters must stay cubes, keep the top glyph): title bar by app theme, taskbar by the Windows taskbar theme (Helpers/ThemedAppIcon); the exe file still has icon I. User decisions 2026-12-17: personal test rework for now,
always credit the original (About, Help → Credits, NOTICE, README, headers of changed BCU files); later maybe a proper
fork of BCU + upstream PRs in a separate repo (following the author's docs/standards/icons there).

## Current status and next steps (resume here)

**Resume here (2026-12-22).** Legacy plan phase 0: all five simple helpers split into `Helpers/<Name>/` library +
thin `.Host` exe with tests (Steam, Windows Update, Store apps, Oculus, Script); pure-logic tests of the core done
(filters / uninstall lists, path and string tools, export, similar names, MSI / modify); process seam `IProcessRunner`
(new `Common` project), whole uninstall tasks tested on fake processes. Tests: 346 integration + 180 unit, build +
analyzers clean. Next (Legacy_Plan.md phase 0): the first run of the end-to-end workflow
(`uninstall.yml`, after a push), then phase 1. Steam uninstalls are tested at the end, together with the user.
0.2.2: leftover search no longer offers things of an installed app with a longer name; real uninstall test
`tools\TestUninstall.ps1` with our own app (Inno, NSIS, MSI; portable compilers must be in PATH).
0.2.3: loud MSI uninstalls really remove the app (`/X`), and an MSI that is still installed never counts as removed.
0.2.6: phase 3 started, uninstall lists are our own project (`Lists/VR.MassPackagePurger.Lists`).
0.2.7: autostart entries are our own project (`Startup/VR.MassPackagePurger.Startup`).
0.2.8: so is the leftover search (`Leftovers/VR.MassPackagePurger.Leftovers`).
0.2.9: so is the app scan (`Apps/*`); the BCU core only runs uninstallers now.
0.2.10: uninstalling too (`Uninstall/VR.MassPackagePurger.Uninstall`); the old `Core` project is gone, `Core.Tools` and `Core.Shared` are left.
0.2.11: they are gone too, rewritten in `Common`; no BCU project and no Windows Forms are left. All phases of Legacy_Plan are done with 0.2.13.
0.2.13: Legacy_Plan phase 7. Our own projects are in `App/`, sorted by theme inside (`Apps`, `Filtering`, `Uninstall`, `Leftovers`, `Startup`,
`Lists`, `Settings`; `Main` for the main window); the namespace follows the folder. Also fixed: the install date of an app without one
was read before its uninstaller was found, so it was always the folder's.
0.2.12: one log, `Logs\MassPackagePurger.log`, for the app, the console and the helpers (over 2 MB it becomes `.old.log`).
Also 0.2.9: the click-through helper could take another program for the uninstaller (a process id used again by Windows), hang
and end that program; only processes younger than their parent count as children now (`ProcessTree`). Its window opens at the
right edge (user, 2026-12-22: the uninstaller's own window in the middle must stay visible).
0.2.5: Legacy_Plan phase 2. All Windows calls of the core live in `Common/VR.MassPackagePurger.Native` (CsWin32), ~25k old lines deleted;
MPP-console accepts "y" piped from PowerShell with a byte order mark (this is what failed on GitHub after 0.2.4).
0.2.4: no BCU windows left. The automation and folder-removal windows are ours (`Helpers/Automatizer`, `Helpers/FolderRemoval`,
look shared through `VR.MassPackagePurger.UI.Shared`), core errors go to the status bar (`IProblemLog`) instead of message
boxes, ObjectListView and all unused Core.Tools code deleted. Next: Legacy_Plan phase 3 and on, until there is no
"Core (from BCU)" folder; all BCU languages for our interface only after that.
0.2.1: an NSIS uninstall that removed nothing is no longer "completed"; quiet or loud is respected per app (Legacy_Plan.md). Known: Script tweaks now really change
settings (BCU opened keys read-only). The design brief
for the UI designer friend is in Documentation/DesignBrief/.


2026-12-17 restructure: solution `VR.MassPackagePurger.slnx`, projects split like Universal Backup Tool (see README "Solution
layout"); the needed BCU projects are ordinary solution projects `VR.MassPackagePurger.Core*` / `.Helpers.*` /
(BCU code inside unchanged in namespaces and style; see Documentation/BCU_Origin.md) and
build with plain `dotnet build` (COM references replaced by late binding); everything else of BCU's source was removed. Scan after the restructure: same 671 apps incl. Steam, Store,
Windows updates. Build + analyzers clean, 165 tests pass.
Next for the BCU code (user, 2026-12-17): cover it with tests as far as possible, then refresh it step by step into our
conventions until it is ours like the rest.
UI smoothness (user, 2026-12-17; first pass 2026-12-18): the big stalls came from groups (on by default since 2026-12-18):
WPF-UI's DataGrid template turns CanContentScroll off while grouping, which killed virtualization (a row for every
app, 0.4-1.4 s per filter/sort/groups toggle). Fixed by setting ScrollViewer.CanContentScroll on AppGrid: now 20-70 ms.
Second pass: column virtualization (20 of 27 columns are hidden, their cells were built anyway); star columns no longer
squash all columns when many are shown (ColumnLayout.Fit: fixed stand-in widths + sideways scroll). Release build, all
actions now <= 70 ms (advanced filtering ~60 ms: WPF-UI ComboBoxes of the list editor). Measure with UIA + WM_NULL polling.
Legacy plan: Documentation/Legacy_Plan.md (2026-12-18: per piece a library, or keep + integrate, or rewrite; thematic
projects; phases 0-7). The current focus.
- Icon: good enough for now (user 2026-12-18), more work on it later.
- UI restyling: another friend of the user works on the visuals. Keep the UI easy to restyle: colours/brushes, sizes and
  styles in resource dictionaries (no hard-coded colours in views), logic out of code-behind, views built from styled
  controls so a purely visual change touches XAML resources only.
- Later (user 2026-12-18), probably after the legacy rework: (a) redesign the About window: a proper layout with
  controls (not a message box), and the licences of every library we use or will use (kept in step with NuGet
  references); (b) installers + GitHub releases, and in-app updates like BCU has (look at how BCU does it, or our own):
  notice when a newer release is on GitHub, update the installed app in place and keep the settings — consider moving
  settings/lists/logs out of the exe folder (e.g. %AppData%\MassPackagePurger) so an update can't touch them.
- Later (user 2026-12-18): all the languages BCU has, not only English + Ukrainian (take BCU's translations of the
  same texts where they exist; our own new strings need translating).
- Then: deep practical testing (real uninstalls with our own Inno test app), our own features/improvements (first the
  ones already noted: Plan.md stage 3 scanners, Steam module, ...), then more.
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
- Changes to the original BCU code are separate commits touching only those projects, each changed file marked in its
  header and listed in Documentation/BCU_Origin.md.
- Do not uninstall/delete anything on the user's PC while developing; the user tests real uninstalls.
- Side by side with the installed original BCU 6.3 (D:\Programs\BCUninstaller): nothing shared (own names, own folder,
  no associations; the core's temp registry export file is unique per call).

Scan speed (measured on the user's PC, 24 cores, ~660 entries; `Logs\MassPackagePurger.log` next to the exe has `[Timing]`
lines per step and source): BCU scan ≈ 5.4 s (was ≈ 9.9 s) after the MSI lookup from Installer registry
data, parallel merge scoring and the NSIS byte search; Windows updates load separately and join the list later.

Small known issues: "Оновлення Windows" is cut in the filter pane (Ukrainian); size units stay MB/GB in Ukrainian.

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
  WPF-UI symbols) → `UI` (WinExe "Mass Package Purger", self-contained win-x64, NOT single-file: the core finds its helper
  exes next to itself). The UI project references the helper exe projects so they are built and copied next to it,
  plus `App/VR.MassPackagePurger.Cli` (MPP-console.exe). Models reference `Apps` (InstalledApp wraps its AppEntry).
- `Tests/VR.MassPackagePurger.Tests` — NUnit unit tests of our code; references Services, ViewModels and Cli.
- `Tests/VR.MassPackagePurger.Integration.Tests` — NUnit tests pinning existing behaviour (theme projects, helper libraries) with
  temp-folder fixtures and fakes; no real uninstalls (user 2026-12-18: keep them in this separate project).
- `Helpers/<name>/` — a helper split into a library (our conventions, testable) + a `.Host` exe (BCU file name); Steam
  first (Legacy_Plan.md).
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

## Decisions / plan (proposed, not yet confirmed)

- Do NOT rewrite the core. Use BCU core (`UninstallTools` + helpers) as an **unmodified** upstream (git submodule or fork), merge upstream periodically.
- Our code in separate assemblies: WPF UI (WPF UI library) + own junk scanners (via `JunkCreatorBase`) + own rules.
- C# conventions (27 rules) apply to OUR code only; vendored upstream code is excluded from analyzers and not reformatted (keeps merges clean).
- Mandatory safety: .reg export + recycle bin/archive backup before removal; admin elevation.
- Portable-friendly, lazy-friendly flows (see user preferences).

### Phases
1. Fork/submodule, build `UninstallTools`, minimal WPF window listing apps (verify core works without WinForms; check coupling to `UninstallToolsGlobalConfig`, `Localisation.resx`).
2. MVP UI: list, search, filters, bulk uninstall (quiet where possible), leftovers window with confidence, backups.
3. Better search: MSI component tables via Windows Installer API (exact files), Store package manifests, better name matching (abbreviations, no-space names, exe paths), own local rules DB ("app X also has folders Y, Z").
4. Optional: install tracking (before/after snapshot or ETW, Revo-like).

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

## Code findings (BCU source, cloned 2026-12-15)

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
