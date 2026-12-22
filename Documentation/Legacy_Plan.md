# Legacy plan: from the BCU code to our own

Status: **finished with 0.2.13 (2026-12-22)**; kept as a record of what was decided and why. Agreed with the user 2026-12-18.

## Rules (user, 2026-12-18)

For every piece of BCU code, in this order of preference:

1. **A good public library / NuGet package** does the job and saves real time → use it. We don't hold on to our own
   code for its own sake.
2. **The BCU code is fine** → keep it, but integrate it for real: move it into our thematic projects, our namespaces,
   our conventions (Documentation/csharp rules in memory), tests. No more "Core (from BCU)" corner.
3. **Neither** → rewrite it ourselves.

Projects are split **by theme first**, then by layer inside the theme (e.g. `Helpers/Steam/` holds the Steam helper's
contracts, logic and exe). Our current projects (Models / Interfaces / Services split by layer only) get the same check.

Licensing: BCU code stays Apache-2.0. A moved or changed BCU file keeps its header and the "Modified in 2026 by
Dorennor for Mass Package Purger (a fork): ..." line, and stays listed in BCU_Origin.md until it is rewritten from
scratch (then it is ours; note it in BCU_Origin.md).

## Where we stand (measured 2026-12-18)

| Project | C# lines | What it is | Who uses it |
| --- | --- | --- | --- |
| Core (UninstallTools) | 15.0k | scan (Factory + 25 InfoAdders), uninstall (UninstallManager, BulkUninstallTask), leftovers (Junk), startup manager, uninstall lists | our Models + Services only |
| Core.Tools (KlocTools) | 15.8k | ~35 helper types we use (PathTools, ProcessTools, RegistryTools, MsiWrapper, WmiQueries, StringTools, Sift4, SysRestore, ...) + ~100 WinForms controls / dialogs / extensions; most WinForms parts are unused | Core, Services, helpers |
| Core.Shared | 15.4k | `ResultWin32.cs` alone is 15.0k lines (Win32 error codes); LogWriter, HelperTools | everything BCU |
| ThirdParty.ObjectListView | 48.5k | WinForms list control (GPL-3.0-or-later) | only the UniversalUninstaller helper's WinForms window |
| Helpers.* (7 exes) | 4.7k | Steam, StoreApps, WindowsUpdate, Oculus, Script: list/uninstall per platform; Automatizer: automates uninstaller dialogs (FlaUI, WinForms window); UniversalUninstaller: removes a folder-only app (WinForms + ObjectListView) | started by Core by exe name; their command lines end up in UninstallString |

Good news: only our Models and Services touch BCU types (`UninstallTools.*`, `Klocman.*`), ViewModels / UI / Cli don't.
That boundary lets us replace the inside step by step without touching the UI.

Old libraries: `System.Management` pinned to 8.x, `Newtonsoft.Json` (Oculus helper only), `FlaUI.Adapter.White`
(Automatizer), WinForms inside the core (MessageBox calls in FactoryTools, JunkManager, RunProcessJunk,
StartupEntryFactory, TaskEntry, ApplicationUninstallerFactory; Klocman.Forms.Tools), hand-written P/Invoke (Klocman.Native,
MsiWrapper, ShellLink) and the giant error table. `TaskScheduler` (dahall) is current and the standard choice: it stays.

## Target layout

Solution folders = disk folders. Names are `VR.MassPackagePurger.<Theme>[.<Part>]`.

```
Common/      Common          — paths, processes, strings, registry, Sift4 ... (the used Core.Tools parts, cleaned)
             Native          — Win32 / MSI / shell interop: CsWin32-generated P/Invoke + small wrappers
Apps/        Apps            — the installed-app model (ApplicationUninstallerEntry → ours), scan orchestration
             Apps.Sources    — where apps come from: registry, MSI, Store, Steam, Scoop, Chocolatey, folders, ...
             Apps.Details    — the InfoAdders (size, certificate, icons, uninstaller type, ...)
Uninstall/   Uninstall       — uninstall manager, bulk task, quiet/loud, restore point hooks
Leftovers/   Leftovers       — junk finders (registry, drive, misc), confidence, removal
Startup/     Startup         — startup entries (run keys, folders, tasks, services, browser helpers)
Lists/       Lists           — uninstall lists (.bcul), filters / conditions
Helpers/     Steam/          — Helpers.Steam (logic, used in-process for the scan) + Helpers.Steam.Host (SteamHelper.exe, thin)
             StoreApps/ WindowsUpdate/ Oculus/ Script/ Automatizer/ UniversalUninstaller/   — same pattern
App/         ViewModels, UI, Cli, Settings (+ Interfaces / Models / Services if they stay, see phase 7)
Tests/       one test project per theme (or one project with theme folders, decided in phase 0)
```

Helpers: the scan should call their logic in-process (no process start per scan, faster, testable). A thin exe stays
only where Windows needs a command line (UninstallString points to it, or the work must run in its own process).

## Architecture while we rework (user, 2026-12-18)

Use the rework to improve the architecture with patterns that pay off here, not for their own sake. Decide per theme
when it moves (phase 3/4); record what was chosen here.

- **Modules by theme** (Apps, Uninstall, Leftovers, Startup, Lists, Helpers/*): each module exposes its contracts and one
  `services.AddXxx()` registration; the app composes modules. Dependencies point inward to contracts, never sideways
  into another module's internals.
- **Ports and adapters** for everything outside the process: processes (`IProcessRunner`), registry (`IRegistry`),
  file system (`IFileSystem`, TestableIO), Windows Update / Store / Steam / services / tasks / MSI / WMI. Started with
  `ISteamEnvironment`. This is also what makes the no-real-uninstall testing possible.
- **Strategies / plugins instead of switches**: `IAppSource` per source (registry, MSI, Store, Steam, Scoop, ...),
  `IAppEnricher` (BCU's InfoAdders, already plugin-like), `IUninstallStrategy` per installer kind (MSI, NSIS, Inno,
  Steam, Store, update, folder-only), `ILeftoverScanner` per leftover kind. New kinds = new class + registration.
- **Scan as a pipeline**: sources → enrichers → merge / dedupe → result, async with `CancellationToken`, progress via
  `IProgress<T>` or `IAsyncEnumerable` so the UI can show apps as they come.
- **No global state**: BCU's static `UninstallToolsGlobalConfig` becomes options (`IOptions` / `IOptionsMonitor`) passed
  in; settings change without statics.
- **Generic Host** (`Microsoft.Extensions.Hosting`) for the WPF app and the CLI: one place for DI, configuration,
  logging (`ILogger`) and lifetime.
- **Async instead of threads**: the bulk uninstall queue on `async`/`await` + `System.Threading.Channels`, no
  `Thread.Sleep` polling; `TimeProvider` for time (already in tests).
- **Data as immutable records** where it fits (scan results, uninstall plans), mutable view models only in the UI layer.
- **MVVM** stays (CommunityToolkit.Mvvm); its messenger for loosely coupled UI events; views restyle-friendly (see
  Project_Context: UI restyling by a friend).
- **Especially when rewriting / integrating BCU code and adopting external libraries** (user): every external library
  (CsWin32, DTF, FlaUI, TaskScheduler, WMI, ...) sits behind our own port, used only by its adapter, so it can be
  swapped or faked and its types don't leak into the app. BCU code that stays is wrapped the same way (an
  anti-corruption layer: our contracts and records outside, BCU types only inside the adapter) until it is rewritten.
  Each moved piece gets its port, adapter, fake and tests in the same step.
- Skipped on purpose: MediatR / full CQRS, event sourcing, microservice-style splits: overkill for a desktop app.

## Library choices

| Need | Now | Choice | Why |
| --- | --- | --- | --- |
| Win32 P/Invoke, error codes | Klocman.Native, ResultWin32 (15k lines) | **Microsoft.Windows.CsWin32** (source generator) | generates exactly the APIs we list; `Win32Exception` / `HRESULT` for errors; drops ~15k lines |
| MSI database / product info | MsiWrapper (hand P/Invoke) | **WixToolset.Dtf.WindowsInstaller** (or CsWin32 Msi* if we need only a few calls) | mature, typed MSI API |
| UI automation of uninstallers | FlaUI.Adapter.White + FlaUI.UIA3 | **FlaUI.UIA3** only | the White adapter is a stopgap for old code |
| JSON | Newtonsoft.Json (Oculus) | **System.Text.Json** (done 2026-12-18) | in the box, already used by us |
| WMI | System.Management 8.x | **System.Management 10.x** (or CsWin32/WMI-less APIs where possible) | current |
| Scheduled tasks | TaskScheduler 2.12 | keep | maintained, standard |
| Logging | LogWriter (own) | **Microsoft.Extensions.Logging** + a small file sink (or Serilog) | DI-friendly, one log for app + core |
| Folder-only uninstaller window | WinForms + ObjectListView (48k lines, GPL) | our WPF window (or fold into the main app's flow) | drops ObjectListView and its GPL notice |
| Settings / app data | next to the exe | `%AppData%\MassPackagePurger` (with the updater work) | survives updates |
| RedSharp.General (user find) | — | not now | 0.x, one maintainer; nothing for registry/files/processes; its unmanaged/shared-memory parts don't fit our needs. DisposableBaseSlim / WeakRefCollection could help later — revisit if a real need shows up |

## Testing without uninstalling anything on the user's PC (user, 2026-12-18)

Debugging real uninstalls by hand is slow, and helpers like Windows Update or Steam are the hardest. Everything must be
provable without touching the user's laptop. Layers, from cheapest:

1. **Pure logic tests.** Everything that only computes: uninstall-string parsing, quiet-switch detection
   (NSIS / Inno / MSI / InstallShield ...), filters, confidence scores, list files. No seams needed.
2. **Seams (interfaces) around the world**, faked in tests:
   - `IProcessRunner`: every process start goes through it. Tests record what *would* run (file, arguments, verb,
     working dir, elevation) and answer with a chosen exit code / output. The golden check of an uninstall is
     "for this entry, quiet and loud, exactly this command runs".
   - File system: **TestableIO.System.IO.Abstractions** (`IFileSystem` + `MockFileSystem`), the de-facto standard.
   - Registry: a small `IRegistry` of our own (no maintained library fits) with an in-memory fake; scanners and
     leftover finders read through it.
   - Platform APIs behind interfaces with fakes: Windows Update (WUA COM), Store (PackageManager), Steam client,
     services, scheduled tasks, MSI database, WMI.
3. **Fixtures on disk, own data only.** Fake Steam libraries (`libraryfolders.vdf`, `appmanifest_*.acf`), Scoop /
   Chocolatey folders, Inno / NSIS uninstaller data files, .lnk shortcuts, in temp folders; registry tests only under
   our own `HKCU\Software\MassPackagePurger.Tests\...` key, created and deleted by the test.
4. **Dry run everywhere.** The CLI already has `/N` (dry run). The app gets the same switch: the whole uninstall /
   leftover flow runs through the fakes of layer 2 and shows what it would run and delete. Lets the user test on the
   laptop with zero risk.
5. **Real end-to-end in throw-away Windows.** The laptop has Windows 11 Home: no Windows Sandbox, no Hyper-V. Instead:
   **GitHub Actions `windows-latest` runners** (a fresh VM per run, free for our public repo, not a fork): install test
   apps (our own Inno and NSIS test installers, an MSI built with WiX, a folder-only app, a scheduled task, a run
   key, a service), run `MPP-console` uninstall + leftover clean, check that everything is gone and nothing else is.
   Steam / Store / Windows Update stay at layers 2-3 there (no accounts on runners); Store can use a self-signed test
   MSIX. Optional later: a local VirtualBox / VMware VM with a snapshot for manual checks.
6. **Scan snapshot.** `MPP-console list /F=json` before / after each refactoring step, compared normalised (names,
   sources, uninstall strings must stay equal). Read-only, safe on the laptop.

## Phases

Each phase: its own commits (BCU-file moves separate from our code, as before), build + analyzers clean, tests green,
the scan snapshot (phase 0) unchanged unless the change is meant to change it, a version bump when it ships.

- [ ] **0. Safety net.**
  - [x] Scan snapshot: `tools\ScanSnapshot.ps1 take <name>` / `compare <a> <b>` (MPP-console list --format=json,
    size and install date ignored; snapshots in git-ignored `.local\`). Baseline 2026-12-18: 671 apps, two scans equal.
  - [x] Characterization tests (Tests\Core): command splitting, uninstaller kind detection (Inno / NSIS fixtures),
    quiet commands (Inno, MSI, Edge, copier), leftover name matching + confidence, Sift4, the exact uninstaller process
    per entry (`UninstallManager.CreateUninstallStartInfo`, BCU change). BCU internals visible to the tests.
  - [x] More pure logic (2026-12-18, 69 tests): Lists (FilterCondition, Filter, UninstallList incl. list files and DTD
    refusal), PathTools / StringTools (inside-folder checks, path equality, version stripping), ApplicationEntrySerializer
    (XML sanitizing, JSON fields), TestForSimilarNames, MSI / modify commands incl. simulate.
  - [x] Steam helper (2026-12-18): split into `Helpers/Steam` library + `.Host` exe; 37 tests on a fake library and a fake
    environment (command line, splitting, libraries, manifests, quiet delete of exactly the app, loud hand-over + cancel).
    Test projects: our unit tests in `Tests/VR.MassPackagePurger.Tests`, behaviour-pinning ones in
    `Tests/VR.MassPackagePurger.Integration.Tests` (user's wish).
  - [ ] Helpers testable without real uninstalls: Steam done (fake library: `libraryfolders.vdf`, `appmanifest_*.acf`,
    workshop / downloading folders; Steam process kill and registry lookup behind seams), then Windows Update (WUA
    behind an interface), Store, Oculus, Script. This pulls phase 4's "logic library + thin exe" forward per helper.
  - [x] Process seam (2026-12-22): `Common/VR.MassPackagePurger.Common` starts with `IProcessRunner` / `IRunningProcess`
    and the Windows adapter `SystemProcessRunner`. Through it: BulkUninstallTask / BulkUninstallEntry / RunUninstaller
    (BCU), AppActions, UninstallHooks, SystemTools, StartupService. Whole uninstall tasks run on fakes
    (`Tests/Shared`). Not through it: UninstallUsingMsi / Modify in UninstallManager (nobody calls them, delete in
    phase 1), the scan's own tools (Scoop, Chocolatey, es.exe; phase 3), ProcessInspector, UI shell links. Not tested:
    the stall check (reads real performance counters) and the automatizer pipe.
  - [x] Real uninstalls on the laptop with our own test app (2026-12-22): `Tests/UninstallTestApp` +
    `tools\TestUninstall.ps1` (Inno, NSIS, MSI; each quiet with leftovers, cancelled, loud). Found and fixed in BCU's leftover search: removing
    "X" also offered the shortcut, autostart entry and registry key of an installed "X Two"; a loud MSI uninstall ran the
    registered `/I` (change) command, which does nothing for packages without dialogs, counted as completed, and all files of
    the still installed app were offered as leftovers. Open: a stuck uninstaller; MSI 3010 / 1641 (removed, restart needed)
    counts as failed as in BCU; a cancelled Inno uninstall (code 1) is "failed", not "skipped". To check in phase 3: `ApplicationEntryTools` merges scan entries with the same text comparison.
  - [ ] Other seams of layer 2 (file system, registry) come with the themes that need them (phase 3).
  - [ ] CI: build + test workflow done, green since 2026-12-22 (`.github/workflows/build.yml`: Release build with warnings as errors, both test
    projects); the end-to-end workflow (layer 5, `.github/workflows/uninstall.yml`: the same script with all three installers)
    is written and starts with its first push. Later: folder-only app, scheduled task, service, a self-signed MSIX.
  - [x] Windows Update helper (2026-12-18): `Helpers/WindowsUpdate` library + `.Host` exe, WUA behind
    `IWindowsUpdateAgent`; `list` output byte-identical to before; 22 tests on a fake agent. Fixed on the way: the busy
    wait threw after 20 polls although the installer was free; an unknown HRESULT crashed the helper; the update id
    went into the WUA search string unchecked (now must be a GUID).
  - [x] Store apps helper (2026-12-18): `Helpers/StoreApps` library + `.Host` exe, PackageManager behind
    `IPackageCatalog`, resources.pri behind `IResourceStrings`; `/query` output byte-identical; 21 tests on fake packages
    with manifest / logo fixtures. Kept BCU rule: a package whose manifest has no Logo or Properties is skipped.
  - [x] Oculus helper (2026-12-18): `Helpers/Oculus` library + `.Host` exe, registry / WMI / client / service behind
    `IOculusEnvironment`, Newtonsoft.Json replaced by System.Text.Json; 14 tests on a fake library (no Oculus on the
    user's PC, so no output comparison: `/query` is empty before and after). Fixed: broken manifest failed the whole
    list, nested match stopped a removal halfway, a library listed twice (volume id + drive letter). 2026-12-22: compared with the original
    BCU 6.3 exe on a fake library. Fixed: manifests with comments / trailing commas are read again; removing an app no longer
    deletes another installed app whose name contains its name (BCU does).
  - [x] Script (tweaks) helper (2026-12-18): `Helpers/Script` library + `.Host` exe, registry behind `ITweakRegistry`;
    `list` output byte-identical; 37 tests (every tweak on an in-memory registry, ids equal to BCU's formula, command
    line, the real adapter only under an own HKCU test key). Fixed: value tweaks opened their keys read-only and never
    worked in BCU. HKLM tweaks (This PC folders, store policies) still need admin rights, as before.
  - [x] NSIS safe mode mix-up (2026-12-22): since 2017 BCU ran a loud NSIS uninstaller directly first and from a temp copy
    (`_?=`, meant to get the exit code) only on the retry, the reverse of what its commit 5e572609 intended. Not swapped
    back: the copy is what broke some uninstallers (upstream #123), and exit codes 1 / 2 from it would pass as "cancelled"
    without a fallback. Instead the copy is gone and the original always runs; if its registry entry and its exe are both
    still there after exit code 0, it counts as skipped (cancelled), not completed. This also ends the temp files that were
    never deleted. A quiet run that
    leaves both behind counts as failed (nobody could cancel it).
  - [x] Quiet or loud per app (2026-12-22): BCU used one "prefer quiet" for the whole task, so an app set to loud ran quietly
    next to a quiet one, and "run again" (meant to show the window) ran quietly too. Now each entry's own choice counts.
- [x] **1. Quick wins (2026-12-22) (no moves).**
  - Delete unused Core.Tools code (WinForms controls, dialogs, extensions nobody calls; verified by build).
  - System.Management → 10.x; FlaUI.Adapter.White out; Newtonsoft.Json → System.Text.Json.
- [x] **2. Native layer (2026-12-22).** `Common/VR.MassPackagePurger.Native`: Windows calls generated by CsWin32, behind typed
  classes (folders, shortcuts, icons, MSI products and components, restore points, sleep, child processes, exit codes).
  Klocman.Native, MsiTools, SysRestore, KnownFolders and ResultWin32 deleted; the unused members of Core.Tools / Core.Shared too
  (another 8.8k lines, found with a syntax-tree scan). The small `LibraryImport` classes of our own projects stay where they are.
  For phase 3 (Apps): a folder that holds files of an installed MSI product must not be listed as an app of its own (the TAEF
  runtime of the Windows Kits is, since equal folder guesses are resolved in a fixed order); MsiInfoAdder lets the raw
  "Version" number overwrite "VersionString". Fixed on the way: the restore point number was read from the wrong place (packed struct), so a point was never finished
  properly; the "common templates" folder was not protected; MSI components were read once per session (now per scan);
  the fallback for child processes never found any. Not tested: making a restore point for real.
- [x] **3. Themes out of Core, one at a time** (small first): Lists → Startup → Leftovers → Apps (Sources, Details) →
  Uninstall. Each: move into its theme project, our namespaces + conventions, replace WinForms calls with interfaces
  (dialogs come from our UI), tests, BCU_Origin.md updated. `Common` takes the used Core.Tools / Core.Shared parts.
  - [x] Lists (2026-12-22): `Lists/VR.MassPackagePurger.Lists` (`AddLists()`), rewritten on our own list models; `Core/Lists` deleted.
  - [x] Startup (2026-12-22): `Startup/VR.MassPackagePurger.Startup` (`AddStartup()`), one `IStartupSource` per kind; `Core/Startup` deleted.
    Compared read-only on the user's PC: same entries and same apps, except the fixes (BCU_Origin.md). Switching, moving and
    deleting tested on own keys and folders, tasks and services on fakes; not tested on real tasks, services and browser helpers.
    Kept from BCU, to decide later: only tasks of the root folder are listed; a service switched on becomes Automatic even if
    it was started on demand.
  - [x] Leftovers (2026-12-22): `Leftovers/VR.MassPackagePurger.Leftovers` (`AddLeftovers()`), one `ILeftoverFinder` per place,
    `ILeftoverSearch` and `ILeftoverActions`; `Core/Junk` deleted, our orphan search moved in. It knows an app only as `LeftoverApp`
    (made by `LeftoverAppFactory` in Services), its texts are ours (`Leftover_Cat_*`, `Leftover_Reason_*`). Compared read-only for
    179 of the 535 apps on the user's PC: files and SOFTWARE keys identical, other differences only the fixes (BCU_Origin.md);
    1.6-2 s instead of 31 s.
    Fixed on the way: since 0.2.5 `WindowsFolders.TryGet` returned a type name instead of the path, so Downloads was unprotected.
    Left for later: the `Junk*` / `Confidence*` texts in the core's Localisation.resx are unused but kept until the languages are
    done; opening a key in Registry Editor still closes a running one; keys of products installed for all users
    (`Installer\UserData\S-1-5-18`) are not searched (as in BCU); searched since 0.5.0.
  - [x] Apps (2026-12-22): `Apps/*` (`AddAppScan()`): `Apps` (model, matching, merging, export), `Apps.Sources` (one `IAppSource`
    per store, plus registry and folders), `Apps.Details` (one `IAppDetail` per detail instead of InfoAdders found by reflection),
    `Apps.Scanning` (`IAppScanner`; options, progress, cancellation instead of static settings and own threads). `Core/Factory` and
    `es.exe` deleted; stores are read in-process. Compared read-only on the user's PC (670 entries): identical except the fixes
    (BCU_Origin.md); 3.0 s instead of 3.8 s. Not tested on real installations: Chocolatey, Scoop, Oculus (none here; fakes only).
    To do with phase 4: the list commands of the helper exes (`list`, `/query`, `l /i`) have no reader any more.
  - [x] Uninstall (2026-12-22): `Uninstall/VR.MassPackagePurger.Uninstall`: `UninstallRun` (which app next, several at a time),
    `UninstallJob` (one app), and small parts for the command, exit codes, collisions, watched processes, stuck ones and the
    click-through helper (`IClickThrough`). The project `Core` is deleted. BCU's tests of phase 0 pass on it; fixes in BCU_Origin.md.
    Kept from BCU, to decide later: a cancelled Inno uninstall is "failed" (same exit code as an error). Decided 2026-12-22: skipped, unless it ran quietly.
- [x] **4. Helpers (2026-12-22).** Automatizer and UniversalUninstaller (`Helpers/FolderRemoval`) are libraries + WPF
  windows on `VR.MassPackagePurger.UI.Shared` (theme, prompts, window helpers of the app); ObjectListView deleted; the core
  opens no windows any more, and the scan calls the helpers' logic in-process (0.2.9). Their list commands are gone (0.2.11); the console ones share
  `HelperProgram` / `HelperCommand`.
- [x] **5. No WinForms left (2026-12-22, 0.2.11).** `Core.Tools` and `Core.Shared` rewritten in `Common`, compared with the old code on
  the texts of a real registry and with a whole scan (672 entries, identical). The "Core (from BCU)" folder is gone.
- [x] **6. Logging (2026-12-22, 0.2.12).** `Common/VR.MassPackagePurger.Logging`: Microsoft.Extensions.Logging with one file for all our
  programs. `Trace` and `ErrorReports` are gone; `LogSkippedPart` also tells the user (status bar, console).
- [x] **7. Our own projects by theme (2026-12-22, 0.2.13).** Models, Interfaces, Services, ViewModels, UI, UI.Shared and Cli moved
  to `App/`. They stay one project each (Services has only about 3,000 lines); inside, the folders and namespaces are themes.

**End state (user, 2026-12-22): no "Core (from BCU)" folder.** Everything in it is moved, rewritten or deleted; a new
`Core` may exist, but only with processed code.

**Only after all phases (user, 2026-12-22): all BCU languages** in our own interface, not only in the core's texts: BCU's
translations reused where the text is the same (deleted ones are in git before 0.2.4), our own texts translated into every
language, Ukrainian checked for completeness, a test that no language misses a key.

**Also after all phases (user, 2026-12-22): documentation, README, licences and credits** brought up to date. Libraries and
people whose code is completely gone are no longer mentioned (README, NOTICE, `Licenses`, About window, BCU_Origin.md). BCU stays
credited: code rewritten from it is still based on it, and its Apache licence asks for the notice.

After this: About window redesign, installers + releases + in-app updates, all BCU languages (see Project_Context).
