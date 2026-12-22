# Code from the original Bulk Crap Uninstaller

Mass Package Purger is built on [Bulk Crap Uninstaller](https://github.com/Klocman/Bulk-Crap-Uninstaller) (BCU) by
Marcin Szeniak. Licence: Apache License 2.0 — [Licenses/BCU-Licence.txt](../Licenses/BCU-Licence.txt) and
[Licenses/BCU-NOTICE.txt](../Licenses/BCU-NOTICE.txt), both shipped next to the program.

Base: upstream commit `30da609384c98ba6e35c6530129541ea4ff3970a` (v6.3).

## Where it lives in our solution

The BCU projects we use are ordinary projects of `VR.MassPackagePurger.slnx` (solution folder "Core (from BCU)"):

| Our project | Original | Output | Role |
| --- | --- | --- | --- |
| `VR.MassPackagePurger.Core` | `UninstallTools` | `VR.MassPackagePurger.Core.dll` | Runs uninstallers, one or many. |
| `VR.MassPackagePurger.Core.Tools` | `KlocTools` | `VR.MassPackagePurger.Core.Tools.dll` | BCU's general helpers (registry, files, processes); unused members deleted. Its Windows calls (`Klocman.Native`, `MsiTools`, `SysRestore`) were rewritten in `Common/VR.MassPackagePurger.Native`. |
| `VR.MassPackagePurger.Core.Shared` | `HelperTools` (+ `GlobalAssemblyInfo.cs`, `app.manifest`) | compiled into each project | Logging, console output; `BcuCode.props` = shared settings of these projects. |
| `Helpers/Oculus/VR.MassPackagePurger.Helpers.Oculus` + `.Host` | `OculusHelper` | `VR.MassPackagePurger.Helpers.Oculus.dll` + `OculusHelper.exe` | Oculus apps. Logic in the library (our conventions, testable through `IOculusEnvironment`), the exe is only its command line. |
| `Helpers/Script/VR.MassPackagePurger.Helpers.Script` + `.Host` | `ScriptHelper` | `VR.MassPackagePurger.Helpers.Script.dll` + `ScriptHelper.exe` | Built-in Windows tweaks shown as removable entries. Logic in the library (our conventions, testable through `ITweakRegistry`), the exe is only its command line. |
| `Helpers/Steam/VR.MassPackagePurger.Helpers.Steam` + `.Host` | `SteamHelper` | `VR.MassPackagePurger.Helpers.Steam.dll` + `SteamHelper.exe` | Steam games. Logic in the library (our conventions, testable through `ISteamEnvironment`), the exe is only its command line. |
| `Helpers/StoreApps/VR.MassPackagePurger.Helpers.StoreApps` + `.Host` | `StoreAppHelper` | `VR.MassPackagePurger.Helpers.StoreApps.dll` + `StoreAppHelper.exe` | Microsoft Store apps. Logic in the library (our conventions, testable through `IPackageCatalog` / `IResourceStrings`), the exe is only its command line. |
| `Helpers/WindowsUpdate/VR.MassPackagePurger.Helpers.WindowsUpdate` + `.Host` | `WinUpdateHelper` | `VR.MassPackagePurger.Helpers.WindowsUpdate.dll` + `WinUpdateHelper.exe` | Windows updates. Logic in the library (our conventions, testable through `IWindowsUpdateAgent`), the exe is only its command line. |
| `Helpers/Automatizer/VR.MassPackagePurger.Helpers.Automatizer` + `.Host` | `UninstallerAutomatizer` | `VR.MassPackagePurger.Helpers.Automatizer.dll` + `UninstallerAutomatizer.exe` | Clicks through NSIS uninstallers that have no quiet mode. The exe is our own WPF window. |
| `Helpers/FolderRemoval/VR.MassPackagePurger.Helpers.FolderRemoval` + `.Host` | `UniversalUninstaller` | `VR.MassPackagePurger.Helpers.FolderRemoval.dll` + `UniversalUninstaller.exe` | Deletes the folder of an app without an uninstaller. The exe is our own WPF window. |
| `VR.MassPackagePurger.UI/Resources/MicrosoftProgram_Install_and_Uninstall.meta.diagcab` | `BulkCrapUninstaller/Resources/...` | `Resources\...` | Microsoft "Program Install and Uninstall" troubleshooter (Tools menu), as in BCU. |

The helper exes keep their original file names: the core starts them by name from its own folder, which is the app's
output folder. Inside, the code keeps BCU's namespaces (`UninstallTools`, `Klocman`, ...) and style, so it can still
be compared with upstream; our conventions and analyzers are off for it (`.editorconfig` section, `BcuCode.props`).

Plan (user, 2026-12-17): cover this code with tests as far as possible, then refresh it step by step (our conventions,
namespaces, nullable) until it is ours like the rest of the solution.

## Left out (not used by Mass Package Purger)

BCU's WinForms program (`BulkCrapUninstaller`), `BCU-console` (ours is `VR.MassPackagePurger.Cli`), `BCU-launcher`, tests,
`NBug_custom`, `NetSettingBinder`, `PortableSettingsProvider`, `SimpleTreeMap` (+ test app), `ObjectListView` (only its folder window used it),
the WinForms editors in `UninstallTools/Controls` and `UninstallTools/Dialogs`, the installer, docs and build scripts. They are all in the upstream repository.

## Our changes (Apache-2.0 section 4b: every changed file says so in its header)

| File | Change |
| --- | --- |
| All project files | Moved and renamed into our solution; shared settings from `BcuCode.props` (.NET 10, self-contained win-x64 helpers). |
| `VR.MassPackagePurger.Core.csproj` | No COM reference, no ObjectListView / WinForms editors, no explicit Microsoft.VisualBasic package, no `es.exe`. |
| `UniversalUninstaller/*` | Rewritten as the `VR.MassPackagePurger.Helpers.FolderRemoval` library and a WPF window; same command line and return codes. Fixes: junctions and symbolic links are deleted without what they point to (BCU emptied their targets); unticking a folder keeps its content (BCU still deleted it); a locked file no longer stops the rest; drives, Windows, Program Files, profile and protected folders are refused. |
| `UninstallerAutomatizer/*` | Split into the `VR.MassPackagePurger.Helpers.Automatizer` library and a WPF window; same command line, pipe and return codes; FlaUI without its White adapter; the button words of all language files in `ButtonWords.cs`. Fixes: an uninstaller the automation gives up on is moved back on screen; the daemon ends when the program that started it is gone; the copies of NSIS 3 (`Un.exe`) are recognised. |
| `KlocTools/*` | Everything nobody calls is deleted (all windows and controls, about 60 files). |
| `UninstallTools`: `Factory/{ApplicationUninstallerFactory,FactoryTools}.cs`, `Uninstaller/NoWayToUninstallException.cs` | No message boxes: a survived failure goes to `ErrorReports` (`VR.MassPackagePurger.Common`) and is shown in the status bar or on the console's error output. |
| `WinUpdateHelper/*` | Windows Update Agent API late-bound instead of the WUApiLib COM reference; then split into the `VR.MassPackagePurger.Helpers.WindowsUpdate` library (`WindowsUpdateManager`, `WindowsUpdateAgent` COM adapter behind `IWindowsUpdateAgent`, `WindowsUpdateCommandLine`, `WindowsUpdateErrors`) and a thin `Program.cs`. Same commands and output; the update id must be a GUID, the busy wait times out only while still busy, an unknown HRESULT is described instead of crashing; two installed revisions of one update stay apart. |
| `UninstallTools/Lists/*` | Rewritten in `Lists/VR.MassPackagePurger.Lists` (same file format and matching rules, tested against BCU's); a list switched off selects nothing. |
| `KlocTools/IO/MsiTools.cs`, `IO/SysRestore.cs`, `Native/*`, `UninstallTools/KnownFolders.cs` | Rewritten in `Common/VR.MassPackagePurger.Native` (typed classes over CsWin32); callers in `UninstallTools` changed to it. |
| `KlocTools/Tools/RegistryTools.cs` | A unique temp file for each registry export (no clash with a running BCU). |
| `OculusHelper/*` | Split into the `VR.MassPackagePurger.Helpers.Oculus` library (`OculusManager`, `OculusEnvironment` adapter for registry / WMI volumes / client / service behind `IOculusEnvironment`) and a thin `Program.cs`. Manifests with System.Text.Json instead of Newtonsoft.Json. Fixes: a broken manifest no longer fails the whole list; a nested match no longer stops a removal halfway; a library listed by volume id and drive letter is listed once; removing an app keeps the files of another installed app whose name contains its name; access denied during a removal is an error, not success. |
| `ScriptHelper/*` | Split into the `VR.MassPackagePurger.Helpers.Script` library (`BuiltInTweaks`, `TweakManager`, `ScriptCommandLine`, `TweakRegistry` adapter behind `ITweakRegistry`) and a thin `Program.cs`; fixed ids instead of computing them (same values, pinned by a test), unused `SystemIcon` and the commented-out OneDrive tweak dropped. Fix: keys are opened writable, BCU opened them read-only so every value tweak (Easy Access, subscribed content, wallpaper quality, mouse acceleration) failed. |
| `SteamHelper/*` | Split into the `VR.MassPackagePurger.Helpers.Steam` library (`SteamInstallation` without singleton, `SteamApps` reader, `SteamUninstaller`, `SteamCommandLine` parser, `SteamCommandSplitter`; registry, Steam processes and the shell behind `ISteamEnvironment`) and a thin `Program.cs`; same commands, output and return codes. |
| `StoreAppHelper/*` | Split into the `VR.MassPackagePurger.Helpers.StoreApps` library (`StoreAppReader`, `StoreAppUninstaller`, `PackageCatalog` adapter behind `IPackageCatalog`, `ShellResourceStrings` behind `IResourceStrings` with a source-generated P/Invoke) and a thin `Program.cs`; same commands, output and return codes. |
| `UninstallTools/Uninstaller/UninstallManager.cs` | Start info of `RunUninstaller` built by `CreateUninstallStartInfo` (testable), started through `IProcessRunner`. Loud NSIS uninstallers always run as they are: the temp copy (`_?=`) and `safeMode` are gone. A loud MSI registered with the "change" command (`/I{code}`) is run with `/X{code}`. |
| `UninstallTools/Uninstaller/BulkUninstallTask.cs`, `BulkUninstallEntry.cs` | Processes started, listed, watched and killed through `IProcessRunner` / `IRunningProcess` (`VR.MassPackagePurger.Common`). A loud NSIS uninstall that leaves both its registry entry and its exe is "skipped" (cancelled), a quiet one "failed", not "completed"; no extra retry for loud NSIS. An MSI whose own `{product code}` key is still there is not "completed" either. Quiet or loud is decided per entry, not once for the task. |
| `UninstallTools/Startup/*` | Rewritten in `Startup/VR.MassPackagePurger.Startup` (Task Scheduler and WMI behind `IScheduledTasks` / `IServiceManager`); the Windows 7 on/off store is gone. Entries are matched to apps by folder, not by text (`C:\Apps\Studio Two` is not inside `C:\Apps\Studio`), and by product name only when they don't run from another app's folder. Fixes: the state byte 06 is "on"; moving an entry writes the new one before deleting the old one, keeps a shortcut's arguments and never overwrites another entry; listing creates no registry keys; 32-bit browser helpers are looked up among 32-bit classes; a failed task switch is reported. |
| `UninstallTools/Factory/*`, `ApplicationUninstallerEntry.cs`, `ApplicationEntrySerializer.cs`, `UninstallerType.cs`, `Properties/Localisation*`, `ThreadedWorkSpreader.cs`, `ListGenerationProgress.cs` | Rewritten in `Apps/*` (model, sources, details, scan); same XML format. Stores are read in-process instead of parsing the output of helper programs; folder sizes are counted by us, without `es.exe` and `Scripting.FileSystemObject`; the scan cache and custom notes are gone. Fixes: Windows features were never listed on newer .NET; the last Chocolatey package was lost; `C:\Apps\Studio Two` was skipped when `C:\Apps\Studio` is a known app; a Steam game moved to another drive kept its old folder, and the new one was offered as an app without uninstaller; folders with only the files of an MSI product were listed as apps; Steam games and tweaks got the date of our helper; linked folders were counted twice; an app without folder rights could end the program; the raw MSI version number replaced the readable one. |
| `KlocTools/Extensions/ProcessExtensions.cs`, `Tools/ProcessTools.cs` | Child processes must be younger than their parent: ids are used again by Windows, and a stranger could be clicked or ended. |
| `UninstallTools/Junk/*` | Rewritten in `Leftovers/VR.MassPackagePurger.Leftovers`: one finder per place behind `ILeftoverFinder`, score values unchanged, items are data and `LeftoverActions` backs up, removes and opens them; folders and keys are read once per search, not once per app. Paths are compared by folder, not by text. Fixes: COM classes are found although their file is gone (BCU skipped missing files, so it found none after an uninstall); apps registered with a shared folder (a drive, Program Files, the Windows folder) no longer own everything in it, such as Windows' firewall rules; folders that hold a known folder and Downloads are never offered; values in another app's folder score low; registry values of every kind are backed up (BCU skipped all but text), a key without a backup is not removed, and the open Registry Editor is not closed for it; a cleanup command that fails is reported; key names with `/` are handled; Store apps' registrations are matched; one unreadable folder or key no longer ends the search of its neighbours. |
| `UninstallTools/UninstallToolsGlobalConfig.cs` | Only what uninstalling needs is left; the scan has options of its own (`AppScanOptions`). |
| `HelperTools` shared project | Also carries `GlobalAssemblyInfo.cs`; `BcuCode.props` replaces BCU's `Directory.Build.props`; internals visible to our integration test project. |

(File paths in the left column are the original BCU paths; in our solution they sit under the projects above.)

2026-12-17: every file of this code was also reformatted with the project formatter (layout only: whitespace, braces,
region names; no behaviour change), commit "BCU code: formatted with the project formatter".
