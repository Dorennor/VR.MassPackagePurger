# BCU feature inventory (1:1 parity checklist)

Every user-facing feature of Bulk Crap Uninstaller 6.3 (upstream 30da6093), found by going through its source
(BCU source: BulkCrapUninstaller main window + all forms/controls/settings, UninstallTools dialogs and core,
BCU-console). Goal set by the user on 2026-12-17: reproduce ALL of it, then add more on top.

Status: `[x]` done in our app, `[~]` partly, `[ ]` missing, `[-]` dropped on purpose (reason given; the user may
overrule). "ours:" = what we add on top or do differently.

Order of work: UI + base first (everything below except real uninstall tests), then the uninstall test app
(Plan.md), then real uninstall tests.

---

## 1. App start and window

- [x] Runs as administrator (UAC prompt at start; manifest `requireAdministrator`, in every build since 2026-12-17).
- [x] Splash/loading while the first scan runs (ours: progress text + core step).
- [x] Window position, size and maximized state remembered.
- [x] First-start setup wizard (BCU FirstStartBox, 6 pages → ours 3): language, show system components / protected / unregistered,
      disable protection, checkboxes vs selection, groups, certificate highlighting, network options.
      ours: 1 look (language reopens the wizard in it, theme + accent previewed), 2 what the list shows + allow protected, 3 list look; no network page. Skip keeps defaults. Help → Setup wizard.
      User 2026-12-17: the first run must also offer language, accent colour and theme (as BCU did); later.
- [x] Header: Settings and Appearance buttons removed (Settings is in Tools, Ctrl+P); theme / accent / language moved
      to Settings → Appearance (language asks to restart on save). User 2026-12-17.
- [-] News popup after an upgrade, feedback nag, donate button (BCU-specific).
- [x] Title shows app name; ours: stats in the header.
- [x] Command line for the GUI: a `.bcul` uninstall list path as argument loads it on start (StartupArgumentTools).
- [x] Auto-load `Default.bcul` uninstall list on start (setting "Automatically load Uninstall List named Default.bcul").

## 2. Application list

### 2.1 Columns (all 20, each can be shown/hidden, reordered, resized; sort by any column)
- [x] Name — [x] grouping by first letter
- [x] Publisher — [x] grouping by publisher (smart: trimmed company names)
- [x] Certificate (signer; validity checked in the background; BCU caches it — ours: no cache, compute in background)
- [-] User rating (BCU online rating service; see 2.6)
- [x] Version — [x] grouping by major version
- [x] Install date
- [x] Size
- [x] Startup (has autostart entries; shows how many / enabled)
- [x] 64-bit (x64 / x86 / ARM / unknown)
- [x] Uninstall command (BCU shows it without the exe path quoting noise; grouping by uninstaller exe)
- [x] Quiet uninstall command (BCU shows the generated quiet command too)
- [x] About URL
- [x] Install source
- [x] Install location
- [x] Uninstaller kind (MSI, NSIS, Inno Setup, InstallShield, Steam, Store app, Windows feature/update, Chocolatey,
      Scoop, Oculus, PowerShell, SdbInst, simple delete)
- [x] System component (yes/no)
- [x] Integrity (uninstaller valid / missing)
- [x] Protected (NoRemove)
- [x] Registry key
- [x] Product code (GUID)
- [x] Custom note (user's own note, edited from the context menu; stored per app)
- ours extra: [x] Excel-style column value filters (main list + startup manager), [x] Source badge, [x] Uninstaller location, [x] Display icon, [x] Install date source (Installer / File times, with column filter), [x] Comment,
  [x] Modify command.
- [x] "Auto-resize all columns" command (View menu).
- [x] Column chooser in the header context menu; layout + sort remembered.

### 2.2 Grouping and selection
- [x] Show items in groups (group by the sorted column, smart keys per column — BCU "UninstallerListUseGroups"). Ours: name → first letter, size → ranges, date → month, other columns → value. [x] smart publisher / major-version keys.
- [x] Select using checkboxes — [x] setting to switch to plain multi-selection like BCU (sidebar + Settings).
- [x] Select all / Deselect all / Invert selection (BCU toolbar buttons).
- [x] Right-click: DECIDED (2026-12-17) — operations act on the checked apps; a right-click on an unchecked row acts on
      that row alone without checking it (BCU checks it); nothing checked → the selected row(s).
- [x] Type-to-find: typing letters jumps to the matching app (BCU SelectItemFromKeystroke).
- [x] Double-click: setting (Settings → Interface): Check/uncheck (default), Uninstall (this row only), Open install
      folder, Do nothing, Show details (default), Open properties.
- [x] Menu (Apps) key opens the context menu; the context menu does not open when nothing is selected.
- [x] Context menu items are enabled per selection (Modify/MSI only for one app with ModifyPath/product code; Open
      folder / web page / Run only when known).

### 2.2a Toolbar (BCU toolStrip, in this order)
- [x] Reload uninstallers | Select all, Deselect all, Invert selection | Uninstall by window/directory/file (target) |
      Uninstall, Uninstall quietly, Modify | Properties | Settings, Help. (ours: header toolbar; select buttons sit above the list)

### 2.3 Colors / highlighting (BCU legend; setting "Highlight special uninstallers", "Highlight missing",
"Highlight certified", color-blind palette)
- [x] Unregistered app (red), Missing/invalid uninstaller (grey), Verified certificate (green), Unverified certificate
      (blue), Windows Store app, Windows feature — ours: source badges already; add row tints + legend popup.
- [x] Color legend: colored dots next to each "Highlight" switch in the side pane + tooltips (no separate window).
- [x] Color-blind mode palette.

### 2.4 Search and filtering
- [x] Search box (BCU: "Search" with comparison method + target property + invert).
- [x] Search options (2026-12-17, options button in the search box; non-default options shown next to it, bad regex flagged): comparison Any / Contains / Equals / StartsWith / EndsWith / Regex, target = any column or one
      property, Invert results. ours: keep the simple box, add an options dropdown.
- [x] Sidebar filters: Hide published by Microsoft [x], Show system components [x], Show protected [x], Show updates [x],
      Show Windows features [~ via source], Show Store apps [~ via source], Show tweaks [x] (hidden by default, as in BCU), Show unregistered [~ Orphan source].
- [x] Show invalid (missing uninstaller) filter.
- [x] Quick filters menu (menu bar; "Only ..." presets show a removable chip next to the search box): Default filters, Only basic applications, Only system components, Everything,
      Only started automatically, Only web browsers, View Tweaks, View Unregistered, View Updates, View Invalid,
      View Windows Features, View Windows Store Apps (each sets the sidebar switches + a search).
- [x] ours: size range, install date range, source chips.
- [x] Advanced filtering = Uninstall lists (2026-12-17: BCU UninstallList used directly, files interchangeable; editor in the filter pane; File menu Open/Save/Save as/From filters/Close, Ctrl+O / Ctrl+S, title shows file + *, ask to save on open/close/exit, command-line .bcul, setting auto-load Default.bcul; ours: the search box still narrows a list) (`.bcul`): list of named filters, each include/exclude with several
      conditions (text, comparison, property, invert); Open..., Save as..., Save as default, Delete default,
      "Add selected applications as filters", context menu Include / Exclude for selected apps. Replaces the sidebar
      while active. Used by BCU-console too.

### 2.5 Treemap
- [x] "Show treemap" (View menu, remembered, resizable by its top edge): squarified size treemap of the shown apps, coloured by source; hover shows the app, click selects it,
      right-click opens the context menu (BCU SimpleTreeMap).

### 2.6 Ratings
- [-] User ratings (BCU online service: rate Useful / Good / Questionable / Bad / Junk / Dangerous, rating column).
      Dropped: it is BCU's own server. Can come back if the user wants.

### 2.7 Status bar
- [x] Total shown / total size; [x] checked count + size. [x] Status text of background work (signature check, Windows updates) next to the stats.

## 3. Context menu on an app (and the same actions in the main menu "Basic / Advanced operations")

Basic operations:
- [x] Uninstall (Del) — via our wizard.
- [x] Uninstall quietly (Shift+Del).
- [x] Modify (runs the app's ModifyPath; enabled only for one app that has it).
- [x] Copy to clipboard: Full information (Ctrl+C), Program name, Product code/GUID, Full registry path,
      Uninstall string; [x] Advanced... (pattern window, remembered in settings: `{PropertyName}` placeholders for every property, insert list,
      "Unescape" option, live preview, Copy all).
- [x] Open in Explorer: Install location, Uninstaller location, Source location (each enabled only when known).
- [x] Open web page (About URL).
- [x] Search online: Google, AlternativeTo, Slant, FossHub, SourceForge, GitHub, FileHippo.
- [-] Rate... (see 2.6).
- [x] Run... submenu: the app's executables found in its folder (sorted best first), click starts one.
- [x] Show properties (Alt+Enter) — Properties window (section 5).
- [x] Custom note... (one or many apps).
- [x] Include / Exclude (only while an uninstall list is active, section 2.4).

Advanced operations:
- [x] Uninstall manually (Ctrl+Shift+Del) = leftover search + removal without running the uninstaller (for broken
      or missing uninstallers, unregistered apps).
- [x] MSI: Install or configure (/I), Uninstall (/X), Quiet uninstall (/X /qb) — "Uninstall using MsiExec" submenu,
      one app with a product code.
- [x] Rename... (changes DisplayName in the registry; registered apps only; protected blocked unless protection is off).
- [x] Disable autostart (all autostart entries of the selected apps).
- [x] Delete registry key (uninstall entry only; confirmation; protected warning).
- [x] Create backup... (Ctrl+B) — export the uninstall registry keys to a .reg file.
- [x] Open key in Regedit (Ctrl+R).
- [x] Take ownership (submenu with the app's folders: takeown + icacls).
- [x] ours already: Open install folder, Open registry key (details pane buttons).

## 4. Uninstalling

### 4.1 Start
- [x] Protected apps warning; skipped unless "Disable protection" (setting done).
- [x] Running processes check before uninstall (BCU ProcessWaiter): lists processes that use files in the app folders,
      Kill all / wait / ignore; Steam is never killed for Steam games.
- [x] Uninstall wizard, BCU pages:
  - [x] Related applications ("you might also want to uninstall": updates, add-ons, other apps of the same
        install folder/publisher — BCU RelatedUninstallerAdder), check to add.
  - [x] Confirmation list: [x] per app "Uninstall" and [x] "Quiet" checkboxes, [x] drag to reorder (handle) + right-click move up/down/top/bottom,
        [x] "Intelligent sort" (setting, default on; applied when the list opens, so it can be rearranged) (simple deletes last, loud before quiet, updates/system/protected later, big first, MSI first).
  - [x] Running apps page (see above); goes on by itself when all are closed.
  - [x] Settings page: quiet, concurrent, restore point (toggles on the confirm step; concurrent = the Settings value).
  - [x] Final page (ours: one summary line on the confirm step, count + size; flags are the toggles next to it): summary (count, total size, quiet/concurrent/restore point flags, "files still used" warning),
        "BEGIN UNINSTALLATION".
- [x] Restore point (Ask/Always/Never), before/after commands, keep awake (done 2026-12-16).
- [x] "Ask to remove loud uninstallers from a quiet task" (ours: notice on the confirm step with "Leave them out"): when quiet is requested but some apps have no
      quiet mode, ask whether to run them loud or drop them.
- [x] Uninstall lock (ours: the wizard is modal): only one uninstall task at a time; main window locked while it runs (BCU hides it).

### 4.2 Progress window (BCU UninstallProgressWindow)
- [x] List with status per app; [x] Id column (#n before the icon), [x] Quiet column (quiet / with its window in the row).
- [x] Skip current (have) + per row (right-click menu): [x] Skip, [x] Terminate (asks first), [x] Run uninstaller again (waiting / failed / skipped one
      queued again with its window), [x] Uninstall manually (held back, leftovers wizard; done if removed), [x] Open install directory, [x] Properties.
- [x] "Put PC to sleep when done" (30 s cancellable countdown once the run and leftover search are over; leftover review waits).
- [x] Cancel / stop after current (BCU Cancel = task Aborted = our "Stop after current").
- [x] Retry failed quiet once, kill stuck quiet, click-through automatizer (settings done).
- [x] Generate missing quiet uninstallers if possible = BCU QuietAutomatization = our "click through uninstallers" setting.
- [-] Disable collision prevention when running uninstallers manually (dropped: BCU only stores the setting, its core never reads it).
- [x] Prevent system shutdown/restart while uninstalling (setting; ShutdownBlockReason + SessionEnding cancel).

### 4.3 Leftovers (BCU JunkRemoveWindow)
- [x] Search after uninstall (setting), for completed / invalid / skipped-and-gone apps.
- [x] List: item path, confidence, uninstaller name; preselect by confidence; hide bad confidence toggle.
- [x] Item context menu: Open (location), Copy (BCU long text, multi-select); [-] Details (reasons are shown inline).
- [x] Export... the shown leftover list to a text file (menu + button).
- [x] Running processes check before removing (files in use).
- [x] Order: commands first, startup/services next, then files and registry.
- [x] Backup: registry .reg export (setting), files to Recycle Bin. [x] BCU "Backup before leftover removal":
      Always / Ask each time / Never (registry export; folder setting).
- [x] Simulation mode.
- [x] Leftover scanners — BCU core already runs all of them (kept): install location, uninstaller location, common
      drive folders (AppData/ProgramData/Documents...), Prefetch, WER reports, specific uninstaller kinds,
      shortcuts, startup entries; registry: Software keys, uninstaller keys, registered applications, COM, AppCompat
      flags, audio policy, debug tracing, tracing, event log, firewall rules, heap leak detection, installer folders,
      UserAssist. ours on top: Stage 3 scanners in Plan.md.

### 4.4 Other uninstall entry points
- [x] Uninstall by window, shortcut or file (Target window: crosshair drag onto a window, or pick a .lnk/.exe, or an
      install folder; can select a folder with many apps) → uninstall quietly.
- [x] Uninstall from directory... (pick a folder → find its uninstaller or registered apps there → offer to run them).
- [x] Clean up "Program Files" folders (BCU ProgramFilesOrphans: folders in Program Files with no app → leftover window).
- [-] Uninstall BCUninstaller (self) — ours: "Uninstall Bulk Crap Uninstaller" in Help menu runs our Inno uninstaller.

## 5. Properties window (BCU PropertiesWindow)
- [x] Tabs: Overview (all entry properties, localized names), Uninstaller information, Registry (all values of the
      uninstall key), Certificate (signer details), plus startup entries; Copy to clipboard, Save to file...
      ours: our details pane stays; the window shows everything.

## 6. Main menu (BCU menu bar) → a real menu bar under the title, 1:1 with BCU (user 2026-12-17: "усі ті менюшки теж
   багацько опцій мають"); Basic / Advanced operations are disabled while nothing is selected.
- [x] Menu bar exists (2026-12-17): File (Reload, Exit), View (panes, Search, Auto-resize columns), Selection (check all,
      uncheck all, invert), Basic / Advanced operations (same items as the context menu), Tools (Settings). Items below
      get added as their features land.
- File: [x] Reload (F5), [x] Open uninstall list (Ctrl+O), [x] Export data of selected (XML in BCU format; ours also JSON/CSV),
  [x] Export to a batch uninstall script (.bat: quiet command if possible, else loud), [x] Create PowerShell remove
  script for Store apps (.ps1), [x] Exit (Alt+F4).
- View: [x] Show toolbar (header toolbar, always shown; adapts to width), [x] panes (our filter/details panes = BCU settings sidebar), [-] status bar toggle,
  [x] Show treemap, [x] Show color legend (sidebar HIGHLIGHT dots), [x] theme ("Use system theme" → our Appearance), [x] Auto-resize columns,
  [x] Search (Ctrl+F / F3).
- Quick filters: see 2.4.
- Basic operations / Advanced operations: see section 3.
- Tools: [x] Startup manager (section 7), [x] Clean up Program Files (orphaned folders), [x] Uninstall by window/directory/file,
  [x] Uninstall from directory, [x] Troubleshoot uninstallation problems (BCU's .diagcab in Resources\, Tools menu; plus our "Show or hide updates" wushowhide.diagcab),
  [x] Start Disk Cleanup (cleanmgr), [x] Install .NET 3.5 (DISM enable NetFx3, asks first), [x] Create a new restore point (frequency set to 0 only while it is made, then restored — BCU leaves it at 0),
  [x] Open "Programs and Features", [x] Open "System Recovery", [x] Settings (Ctrl+P).
- Help: [x] Open help (F1; local Help/Help.en|uk.html like BCU_manual.html), [x] Start setup wizard, [x] Check for updates (GitHub releases), [-] Submit feedback, [x] Reset settings,
  [x] Uninstall this app (Inno unins000.exe), [x] About (version, licences), [x] Open debug window
  → ours: open logs folder.

## 7. Startup manager (BCU StartupManagerWindow) — done 2026-12-16 (Tools → Startup manager)
- [x] All autostart entries: Run/RunOnce registry keys (user + machine, 32/64), Startup folders, services,
      scheduled tasks, browser helper objects.
- [x] Columns: Program name, Enabled (toggle), Publisher, Type, Location, Command; type chips + search (ours).
- [x] Actions: Enable/Disable, Delete, Run command, Open executable location, Open link location, Copy, Create backup,
      Move to registry, Run for all users, Refresh, Export...
- [x] After closing (if anything changed), the app list's Startup column is refreshed.

## 8. Settings (BCU SettingsWindow + sidebars) — ported 2026-12-16, remaining:
- [x] Scan sources, program folders, removable drives, auto-detect folders.
- [x] Quiet / retry / kill stuck / click-through / daemon / concurrency / one loud / restore point / simulate /
      ignore protection / before+after commands / leftover options / protected folders.
- [x] Double-click action: Show details (default) / Open properties / Toggle check / Uninstall / Open folder / Do nothing.
- [x] Interface: checkboxes vs selection, groups, highlight special / missing / certified, color-blind mode,
      [-] DPI-aware (WPF always is), [x] language.
- [x] Message boxes: "Search for junk after uninstalling" Always/Ask/Never,
      "Always show junk with low confidence" [x], "Ask to remove loud uninstallers from a quiet task" [x] (setting),
      [-] "Never ask for feedback".
- [x] Intelligent uninstaller sorting (setting), [x] Generate missing quiet uninstallers (= click-through), [-] Disable collision prevention (dead setting in BCU),
      [x] Prevent shutdown.
- [x] General → Filtering defaults: Settings → Interface → "What the list shows" (same switches as the filter pane).
- [x] Auto-load Default.bcul.
- [-] Caches (certificate cache, info cache, "Clear caches") — user rule: never show stale data.
- [-] Update check, usage statistics, user ratings (BCU services).
- [x] ours: theme/accent, protected folders with Vortex markers.

## 9. Keyboard shortcuts (BCU SetupHotkeys)
- [x] F5 reload; [x] Ctrl+F search; [x] F3 search; [x] Ctrl+O open uninstall list; [x] Alt+F4 exit (Windows does it);
  [x] Del uninstall; [x] Shift+Del quiet uninstall; [x] Ctrl+Shift+Del uninstall manually; [x] Ctrl+C copy full info;
  [x] Alt+Enter properties; [x] Ctrl+B registry backup; [x] Ctrl+R open in Regedit; [x] Ctrl+P settings;
  ours: [x] Space toggle check (all selected rows), [x] Ctrl+A select all rows (then Space checks them) / Ctrl+Shift+A uncheck all / Ctrl+I invert checks (list focused), [x] Esc clears search.

## 10. Import / export formats
- [x] Export selected apps: BCU XML (ApplicationEntrySerializer) — same format so BCU can read it; ours also JSON.
- [x] Uninstall lists `.bcul` (XML of filters) — open/save, compatible with BCU and BCU-console.
- [x] Batch uninstall script `.bat`, Store apps PowerShell remove script `.ps1`.
- [x] Leftover list export (text).
- [x] Startup entries export.
- [x] Properties "Save to file".

## 11. Command line (BCU-console)
- [x] `list [/F=json|xml]`, `export <file> [/F=json|xml]`, `uninstall <list.bcul> [/Q] [/U] [/V] [/N dry run]
      [/J=<level> junk cleanup]`, return codes 0 / 1 / 1223. ours: MPP-console.exe (VR.MassPackagePurger.Cli) next to the main exe,
      on our core and Settings.json (never written); first Ctrl+C = stop after current; uninstall without /N needs an elevated prompt;
      junk respects protected folders + the registry backup setting.|xml]`, `export <file> [/F=json|xml]`, `uninstall <list.bcul> [/Q] [/U] [/V] [/N dry run]
      [/J=<level> junk cleanup]`, return codes 0 / 1 / 1223. ours: same verbs in a console mode of our exe or a
      separate small exe; later (after the GUI parity).

## 12. Scan sources (core — all kept)
- [x] Registry, MSI, drives (unregistered), predefined rules/tweaks (ScriptFactory), Steam, Store apps, Windows
      features, Windows updates, Chocolatey, Scoop, Oculus. Info adders (icons, sizes, executables, certificates,
      quiet uninstall string generators for NSIS/Inno/MSI, web browser marker...).
- ours: faster core (≈5.4 s), Windows updates join later, no cache.

---

## 13. User notes 2026-12-17 (on top of parity)

1. [x] Details pane: must be hideable with a button; current content is "a primitive mess of text boxes" — redo it
   prettier, with MORE useful info and NO duplicates of the list columns.
2. [x] Horizontal scroll with mouse wheel tilt (Logitech G502 X) does not work in the list → handle WM_MOUSEHWHEEL.
3. [x] The details pane eats too much space. Make the details view a setting:
   - Slide-over panel (default): slides over the list from the right, closes when clicking anywhere else / Esc;
   - Popup window on double-click (like BCU Properties);
   - Docked side panel (current behaviour, with a hide button);
   - Off.
   Content ideas (useful, not duplicated): what will happen on uninstall (uninstaller kind, quiet possible, MSI code),
   folder size breakdown + open, autostart entries (with enable/disable), certificate (signer, valid), executables
   found (Run), registry key (open/backup), install source, related apps (updates/add-ons), protection/system flags
   explained in words, custom note, leftovers risk (protected folders, Vortex).
4. [x] Install date with TIME for exact sorting. The registry InstallDate value has only the day (yyyyMMdd). Time can come
   from the uninstall key's last write time (when it is on the same day as InstallDate), else from the install folder /
   uninstaller file creation time; show where it came from (we already show the date source). Display "yyyy-MM-dd HH:mm"
   with a setting for date only.
   Done: "yyyy-MM-dd HH:mm". Also fixed: Steam games (no InstallDate value) showed the folder's LAST WRITE time from
   BCU (= last patch day) or steam.exe's date; now the game folder's creation time is used.
   Done 2026-12-17: Settings → Interface → App details: Slide-over (default; double-click or "Show details", closes on a
   click elsewhere / Esc), Docked (hide button in the pane header), Off (Properties window). New content: chips, size +
   install date tiles, notices explaining flags, how it uninstalls (+ product code, commands in an expander),
   locations with open/copy, autostart entries with "Disable all", signature, note, actions (Uninstall, Properties,
   website, Google). Properties window: Overview / Uninstaller file / Registry / Certificate / Autostart, copy/save.
   Also fixed (user report): scrollbars overlapped content — every scroll area now has a gutter.
