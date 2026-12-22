# Mass Package Purger (ex VR.BulkUninstaller) — implementation plan

> Historical plan written while the project was VR.BulkUninstaller; paths like `external/BCU` and `VR.BulkUninstaller.Core`
> now are the `VR.MassPackagePurger.*` projects (see README "Solution layout"). The BCU core was rewritten since (Legacy_Plan.md).
> Still open from here: stage 3 (better leftover search).

Working title. Status markers: [ ] todo, [~] in progress, [x] done.

## 0. Repository layout (decision 2026-12-15)

Own private repo `Dorennor/VR.BulkUninstaller`. BCU was first an unmodified submodule; on 2026-12-15 (user decision) its source
was bundled into `external/BCU` (base upstream commit 30da6093, see `external/BCU-UPSTREAM.md`) so core changes (scan speed)
live in our private repo.

- Core changes are ordinary commits under `external/BCU`, kept small and self-contained, so they can later go to a public
  fork `Dorennor/Bulk-Crap-Uninstaller` (Actions disabled, remote `mine`) as upstream PRs.
- Upstream updates: merge the new upstream source into `external/BCU` by hand (diff from 30da6093), build, test.
- Prefer fixes in our own code (wrappers, scanners, post-processing); touch the core only where it is the real bottleneck.
- Licensing: BCU is Apache-2.0. Ship its `Licence.txt` + `NOTICE` in the installer (`licenses\BCU\`), mention it in README and
  the About page. Our code: license chosen when the repo goes public (MIT or Apache-2.0).
- Name must not imitate BCU branding (own name, own icon).

```
VR.BulkUninstaller/
  external/BCU/                       submodule (UninstallTools, SteamHelper, StoreAppHelper, ... built from source)
  VR.BulkUninstaller/                 WPF app (net10.0-windows, WPF-UI, CommunityToolkit.Mvvm, MS DI)
  VR.BulkUninstaller.Core/            our logic, no UI: app catalogue wrapper, scanners, rules, Steam module, backups
  VR.BulkUninstaller.Tests/           NUnit
  installer/                          Inno Setup script + Build-Installer.ps1
  tools/Deploy.ps1                    build installer, install silently to D:\Programs\<App>
  Project_Context.md  Analysis.md  Plan.md  README.md
```

Packaging constraint: BCU core finds its helper exes (SteamHelper.exe, StoreAppHelper.exe, UninstallerAutomatizer.exe,
ScriptHelper.exe, UniversalUninstaller.exe …) next to its own assembly → **folder deployment, not single-file**.
Installer installs the folder; app requires admin (BCU manifest is requireAdministrator, uninstalling needs it).

## Stage 1 — skeleton + core proof
- [x] git init, .gitignore, .editorconfig (from GamesProgressTracker), submodule at upstream HEAD (v6.3).
- [x] Solution (.slnx) with our 3 projects + referenced BCU projects (UninstallTools, KlocTools deps, helper exes).
- [x] Analyzers / code style enforced for our projects only; BCU projects keep their own Directory.Build.props.
- [x] Build helper exes into our output folder (post-build copy or ProjectReference with ReferenceOutputAssembly=false).
- [x] Minimal WPF window: load the app list through `ApplicationUninstallerFactory` with progress; show name/publisher/size/date/source.
- [~] Verify: list matches BCU's on this PC (count, Steam games, Store apps), no WinForms window appears.

## Stage 2 — MVP (replaces БЦУ for daily use)
Main window (WPF-UI FluentWindow, own solid "graphite" palette instead of Mica, light/dark/system theme + accent presets):
- [x] App list: DataGrid with virtualization; checkbox bound to `IsChecked` on the item view model (fixes problem 1);
      columns: icon, name, publisher, version, install date, size, source, startup, 64-bit; column chooser, remembered widths/order/sort.
- [x] Search box (name, publisher, path) with instant filter.
- [~] Filter panel as chips/toggles (done: sources, size chips + range slider, date chips + From/To, system/updates/protected; todo: hide Microsoft, publisher, startup, presets) (problem 5): source (Registry / MSI / Steam / Store / Chocolatey / Scoop / Windows feature/update / orphan),
      hide Microsoft, hide system components, protected, size range, install date range, publisher, has startup entry,
      "not used for N days" (later), saved filter presets.
- [ ] Grouping (none / date / publisher / source) — optional, off by default.
- [x] Details pane for the selected app (certificate still todo) (paths, uninstall strings, registry key, certificate) + "open folder / open regedit".
- [~] Uninstall flow (built, NOT tested by the user with a real uninstall): confirm dialog → queue (sequential, quiet where possible) → progress page → leftovers page.
- [~] Leftovers page (flat list grouped by app, confidence pill, reasons, preselect Good+; categories/game saves todo): tree grouped by app and category (Program / Settings / Game saves / Cache / Registry / Shortcuts / Startup / Tasks),
      confidence + "why" for each item, preselect Good+, game saves never preselected.
- [x] **Leftover search runs for every selected app whose files/registry are gone, regardless of task status** (fixes the Ixion case).
- [~] Backups before deleting (done: .reg export + Recycle Bin, history window with the backup folders; todo: zip mode, restore from the window): registry → .reg export, files → zip (or Recycle Bin, setting); history page with restore.
- [~] Protected paths (problem 2) (done: built-ins + user list + Vortex markers, enforced at delete; todo: UI, Steam/Epic/GOG libraries, "never suggest"): global list, never shown and never deleted; built-in presets
      (Vortex staging + AppData, MO2, Steam/Epic/GOG libraries, Ludusavi backups, OneDrive/Google Drive roots), user entries;
      enforced again at delete time. "Never suggest this" action on any leftover item.
- [~] Install date sanity (problem 7): reject future / pre-1995 dates → fall back to file times; show date source in details; sort by DateTime.
- [x] Window state (problem 8): save RestoreBounds + last non-minimized state on close; restore maximized correctly; multi-monitor safe.
- [x] User requests 2026-12-15: app icons next to names (like BCU); fully customizable table (show/hide/reorder columns,
      remembered widths/sort); search bar right above the table (browser-like, Ctrl+F); richer look beyond plain "Win11 cosplay":
      own accent colors, stat cards, colored source badges, size bars, selection action bar, subtle animations — no gimmicks.
- [x] Settings window (2026-12-16; BCU settings ported: scan sources + program folders, quiet/retry/kill stuck, click-through automatizer + daemon, concurrency + one loud, restore point Ask/Always/Never, keep awake, ignore BCU protection, simulate, before/after commands, leftover preselect/unlikely/.reg backup + folder, protected folders UI. Dropped on purpose: caches (stale data), ratings/statistics/update checks, toolbar/legend/treemap toggles. Todo: double-click action, certificate check, appearance inside the window): theme, scan sources, quiet uninstall, backup location/mode, protected paths, junk confidence default.
- [ ] App data backup + Export/Import (same pattern as Universal Backup Tool / Games Progress Tracker).
- [ ] Inno installer + Deploy.ps1; version 0.1.0.

## Stage 3 — better uninstall + leftovers (our scanners, in VR.BulkUninstaller.Core)
- [ ] **Steam module** (problem 4), replaces SteamHelper loud mode:
      1. if Steam is not running: start it; wait until ready (process up AND `HKCU\Software\Valve\Steam\ActiveProcess\ActiveUser` ≠ 0
         AND steamwebhelper alive), with timeout and status text;
      2. send `steam://uninstall/<appid>`; if the manifest is still there after N s and no Steam dialog appeared → resend once;
      3. wait for `appmanifest_<id>.acf` to disappear, with progress, timeout and Cancel;
      4. multiple Steam games → one by one, Steam started once.
- [x] App fingerprint collected **before** uninstall: registry (name, publisher, paths), exe version info (CompanyName, ProductName,
      FileDescription), Steam appid + publisher/developer, Unity `*_Data\app.info` (company/product → exact `LocalLow\<Company>\<Product>`),
      Unreal project name (`<Project>\Binaries` → `LocalAppData\<Project>\Saved`), Squirrel/Electron (`LocalAppData\<App>\Update.exe`).
- [x] Name normalization for matching: case, punctuation (`R.E.P.O.` → `repo`), spaces/CamelCase (`BulwarkStudios` ↔ `Bulwark Studios`);
      short names (≤4) allowed only when confirmed by a second signal (publisher parent folder, app.info, Ludusavi).
- [x] **Ludusavi manifest** scanner: download/cached `manifest.yaml` (mtkennerly/ludusavi-manifest), refresh weekly; match by Steam id / title;
      paths go into the "Game saves / config" category.
- [x] Empty parent cleanup: after removing `LocalLow\BulwarkStudios\Ixion`, propose `BulwarkStudios` if it becomes empty.
- [ ] Install folder left empty after the uninstaller → propose it (BCU leaves these, upstream #162).
- [x] Extra registry/system scanners: scheduled tasks (#1047), services, firewall rules (exists), file associations, context-menu handlers.
- [ ] Orphan scan (no uninstall): folders in AppData / LocalAppData / LocalLow / ProgramData / Documents\My Games that match no installed app —
      "Leftovers of removed apps" page, all items Questionable by default.
- [x] Leftover regression tests: fixture folder trees + fake app entries (R.E.P.O., Ixion, Discord, Blender versions, Vortex Fallout 4 case).

## Stage 3b — evidence-based leftover analysis (user idea 2026-12-22; after the legacy work)
Fuzzy names alone are the weak part of BCU: they become one signal of many. Order = value.
Built in 0.3.0 (Project_Context.md says how it decides); open is only what has no tick.
- [x] **Benchmark**: fake folders of 71 real apps and 800 games, compared with 0.2.20 (`SearchComparisonTests`).
- [ ] **Benchmark with real apps** (only by hand, only if the user agrees). CI machine: snapshot, install a real app (winget), start it, uninstall, snapshot → files and keys
      that are truly its leftovers, labelled automatically. Measure precision (nothing foreign offered) and recall per change.
- [x] **Facts before guesses.** What the installer recorded: MSI component tables, Inno `unins000.dat`, Steam / Unity / Unreal
      metadata, Ludusavi, the app fingerprint of stage 3. A recorded path needs no scoring.
- [x] **Ownership instead of similarity.** Every candidate is compared with all apps, installed ones included, and goes to the
      best owner; unclear between two → rated unlikely, never dropped (user 2026-12-22). Solves the "X" / "X Two" class of errors as a whole.
- [x] **Weighted evidence** (hand-made weights) (probabilistic record linkage, Fellegi-Sunter): each signal adds log-odds: name similarity
      (n-grams, Jaro-Winkler), rare words count more than "Studio" or "Games" (IDF), publisher, signer of the files inside,
      paths mentioned in the registry / configs, file dates next to the install date. The review list shows the reasons.
- [ ] **Weights learned from the benchmark**: logistic regression (ML.NET, offline), compared with hand-made weights; kept only
      if better. Protected paths and "still installed" stay hard rules no score can overrule.

## Stage 4 — optional / later
- [ ] MSI component tables via Windows Installer API (exact files/keys for MSI apps).
- [ ] Install monitoring (snapshot before/after or ETW) — Revo/Total Uninstall style.
- [ ] Last-used info (UserAssist / Prefetch) → "not used for N days" filter.
- [ ] Other launchers: Epic, GOG, EA, Ubisoft, Battle.net uninstall via their own commands.
- [ ] Upstream PRs for generic core fixes.

## Conventions
- Our code: the 27 C# rules (csharp-formatting-rules memory), DI, options, tests, analyzers clean.
- Submodule code: untouched, not reformatted, excluded from our analyzers.
- UI language: English (like other apps); chat Ukrainian.
- No GitHub releases / pushes unless asked; repo visibility decided later.

## Requests 2026-12-15 (later)

- [x] Theme "Like Windows" + Windows accent by default.
- [x] Size range slider (min/max) and install date From/To filters next to the preset chips.
- [x] Localization: resource-based UI strings, English default, Ukrainian, switch in Appearance (restart to apply); the BCU core follows the app language (its progress texts came in the Windows language).
- [x] Settings: port everything from BCU's settings (Settings window, 2026-12-16).
- [x] Speed up the BCU core (done 2026-12-16, scan ≈9.9 → ≈5.4 s; source bundled in our private repo instead of a fork, 2026-12-15): parallel MSI component lookup, faster duplicate merge (now each entry vs each entry). Measured scan ~8 s: registry 1.9, missing info 3.0 (waits on MSI lookup ~3), merge 1.2, info for merged 1.3; Windows updates 4.8 now run in parallel. Candidates for upstream PRs.

## Full BCU parity — requested 2026-12-17 (do ALL of it, then add more on top)

**The complete checklist is BCU_Features.md** (every BCU feature found in its source, with status). The list below was
the first quick pass; BCU_Features.md is the one to work from.

User: "we must reproduce the functionality COMPLETELY, literally EVERYTHING, then add more on top; now it is cut down.
First finish the UI and the whole base, testing with real uninstalls comes after."

Order: UI + base first → then the test app (see "Uninstall test app") → only then real uninstall tests.

### Elevation
- [x] Admin manifest in every build (Windows asks via UAC at start, like BCU). Before: only Release had it.

### Columns (BCU has 20; all must be addable from the header menu, hidden ones off by default)
- [ ] Name, Publisher, Version, Install date, Size, Source (have)
- [ ] Certificate (signer + valid/invalid, BCU "AdvancedTestCertificates"), User rating (BCU online ratings — decide: likely drop,
      service is BCU's), Startup (has autostart entries), 64-bit, Uninstall command (have), Quiet uninstall command,
      About URL, Install source, Install location (have), Uninstaller kind (MSI / NSIS / Inno / Steam / Store...),
      System component, Integrity (uninstaller valid / missing), Protected, Registry key (have), Product code (GUID),
      Custom note (user's own note per app, stored in our settings).
- [ ] Extras on top: Uninstaller location, Display icon path, Install date source, Last used (later), Leftover risk.

### Context menu on a row (BCU's, all of it)
- [ ] Uninstall / Uninstall quietly / Uninstall manually (just delete files+registry entry, for broken uninstallers)
- [ ] MSI submenu: Install or configure (/I), Uninstall (/X), Quiet uninstall (/X /qb), Uninstall using MsiExec...
- [ ] Modify (runs ModifyPath)
- [ ] Copy to clipboard: Full information, Program name, Product code, Full registry path, Uninstall string, Advanced...
      (template editor, BCU AdvancedClipboardCopy)
- [ ] Open in Explorer: Install location, Uninstaller location, Source location
- [ ] Open web page (About URL); Search online: Google, AlternativeTo, Slant, FossHub, SourceForge, GitHub, FileHippo
- [ ] Registry: Open key in Regedit, Create backup (.reg), Delete registry entry, Rename (display name), Take ownership
- [ ] Disable autostart (entries of this app)
- [ ] Exclude / Include (hide from list, BCU "Exclude"), custom note
- [ ] Run... (start the app's main executable), Properties
- [ ] Rate... (BCU ratings — decide)

### Double-click and keyboard
- [ ] Double-click action setting: Do nothing / Properties / Uninstall (BCU) + ours: Toggle check, Open install folder.
- [ ] Del = uninstall checked, Shift+Del = quiet, Enter = properties, Space = toggle check, Ctrl+A/Ctrl+Shift+A/Ctrl+I select
      all / none / invert, Ctrl+C copy name.

### Main menu (BCU File / View / Quick filters / Basic ops / Advanced ops / Tools / Help) → our header "More" menu
- [ ] File: Reload, Open uninstall list (.bcul / our json), Export data of selected (xml/csv/json), Export batch uninstall script,
      Create PowerShell remove script for Store apps.
- [ ] View: color legend, auto-resize columns, panes (have), theme (have).
- [ ] Quick filters: Default, Only basic apps, Only system components, Everything, Only autostart, Only web browsers,
      View Tweaks / Unregistered (orphans) / Updates / Invalid / Windows features / Store apps.
- [ ] Selection: Select all / Deselect all / Invert selection (toolbar buttons in BCU).
- [ ] Tools: Startup manager window (all autostart entries, enable/disable/delete — BCU StartupManagerWindow), Clean up
      "Program Files" folders (BCU ProgramFilesOrphans), Uninstall by window / folder / file (crosshair target, BCU
      TargetWindow + "Uninstall from directory"), Troubleshoot uninstall problems (MS troubleshooter link), Start Disk Cleanup,
      Install .NET 3.5 feature, Create restore point now, Open "Programs and Features", Open System Restore.
- [ ] Help: About (licences incl. BCU Apache-2.0), open logs folder, reset settings. (No feedback / stats. Update check: added in 0.4.0 at the user's request.)

### Windows / dialogs
- [ ] Properties window (all entry fields, certificate, registry values, startup entries, executables found) — BCU PropertiesWindow.
- [ ] Advanced filtering (rule editor: field / contains / regex / exclude, saved filter presets) — BCU FilterEditor +
      UninstallListEditor (.bcul lists), our search stays on top.
- [ ] Uninstall confirmation: related apps suggestion ("also remove updates / add-ons of X", BCU RelatedUninstallerAdder),
      intelligent order (BCU AdvancedIntelligentUninstallerSorting), loud/quiet per item.
- [ ] Color coding like BCU legend (orphan, invalid, protected, system, Store, update...) in our palette + legend popup.
- [ ] Status bar info (counts / size / selected) — have in header; check parity.
- [ ] Command line (BCU-console args: /uninstall list, /quiet, /simulate ...) — later.

### Uninstall test app (before any real uninstall test)
- [x] `Tests/UninstallTestApp` (run by `tools\TestUninstall.ps1`, 2026-12-22): tiny exe + Inno Setup script (our usual Inno flow), own AppId, installs to Program Files,
      writes leftovers on purpose (AppData, LocalLow\Publisher\Product, registry HKCU\Software\Publisher, a startup entry,
      an empty publisher folder), so uninstall + leftover search can be tested repeatedly. Install it, uninstall it with our app,
      check leftovers; repeat for quiet / loud / click-through.

### Sources explained (user question 2026-12-17)
- "MSI" = Windows Installer packages (.msi setup files, e.g. Visual C++ runtimes, many corporate apps), NOT Microsoft Store.
  Store apps are their own source ("Store").
