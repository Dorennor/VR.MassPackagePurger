# Mass Package Purger

By Dorennor. A personal rework of [Bulk Crap Uninstaller](https://github.com/Klocman/Bulk-Crap-Uninstaller) (BCU) by Marcin Szeniak:
a new WPF interface (Fluent style, English and Ukrainian) on BCU's own scanning, uninstalling and leftover-search core.
Without BCU none of this would exist — all credit for the core goes to its author and contributors.

> **Status: test rework for personal use.** It is not an official BCU release and not a finished product. Real
> uninstalls are still being tested. If it turns out well, the plan is a proper fork of BCU and pull requests to the
> original project; until then please don't report problems with Mass Package Purger to the BCU project.

## What it does

- Everything BCU 6.3 does, reproduced first (checklist: [Documentation/BCU_Features.md](Documentation/BCU_Features.md)):
  bulk and quiet uninstall, leftover search, uninstall lists (`.bcul`, compatible both ways), startup manager,
  orphaned folders, target uninstall, exports, the console app — then our own improvements.
- Runs side by side with an installed BCU: own name, own folder, own settings (`Settings.json` next to the exe), no file
  associations, nothing shared.
- `MPP-console.exe` is the counterpart of `BCU-console.exe` (same verbs, switches and return codes).

## Solution layout

| Project | Contents |
| --- | --- |
| `Common/VR.MassPackagePurger.Common` | Interfaces to the outside world and their Windows adapters (starting and watching processes), used by the core and the services. |
| `VR.MassPackagePurger.Models` | Data shapes: installed apps, leftovers, settings, uninstall lists, search. |
| `VR.MassPackagePurger.Interfaces` | Service interfaces. |
| `VR.MassPackagePurger.Services` | Services on the BCU core (catalogue, uninstall runner, leftovers, startup, settings store) and their helpers. |
| `VR.MassPackagePurger.ViewModels` | View models, presentation models, UI service interfaces and the UI strings (`Resources/Strings*.resx`). |
| `VR.MassPackagePurger.UI` | WPF app `MassPackagePurger.exe`: windows, controls, WPF services, help pages, icon. |
| `VR.MassPackagePurger.Cli` | `MPP-console.exe`. |
| `Tests/VR.MassPackagePurger.Tests` | NUnit unit tests of our code. |
| `Tests/VR.MassPackagePurger.Integration.Tests` | NUnit tests that pin existing behaviour (BCU code, helpers) with fixtures and fakes, no real uninstalls. |
| `VR.MassPackagePurger.Core`, `.Core.Tools`, `.Core.Shared` | The original BCU core (UninstallTools, KlocTools, HelperTools): finds apps, uninstalls, searches leftovers. |
| `VR.MassPackagePurger.Helpers.*`, `Helpers/` | The original BCU helper exes (moving into `Helpers/<name>/`: a library + a thin exe, Steam done): Steam, Store apps, Windows Update, Oculus, Script, Automatizer, UniversalUninstaller. |
| `VR.MassPackagePurger.ThirdParty.ObjectListView` | List control bundled by BCU, used by the UniversalUninstaller helper. |
| `Licenses/` | BCU licence and NOTICE. |
| `Documentation/` | Project context, BCU feature checklist, origin of the BCU code ([BCU_Origin.md](Documentation/BCU_Origin.md)), plan, analysis. |
| `tools/IconGen` | Renders the app icon. |
| `tools/ScanSnapshot.ps1` | Read-only scan snapshot before / after a refactoring step. |

## Build

```
dotnet build VR.MassPackagePurger.slnx
dotnet test VR.MassPackagePurger.slnx
```

.NET 10 SDK on Windows; nothing else (the BCU core builds with plain `dotnet build`). The app asks for administrator
rights at start, like BCU. Output: `VR.MassPackagePurger.UI\bin\<configuration>\net10.0-windows10.0.18362.0\win-x64\`.

## Credits and licences

- **Mass Package Purger** (our code) — Apache License 2.0, the same licence as BCU: [LICENSE](LICENSE).
- **Bulk Crap Uninstaller** (`VR.MassPackagePurger.Core*`, `VR.MassPackagePurger.Helpers.*`) — Apache License 2.0, © Marcin Szeniak.
  Licence and NOTICE: `Licenses/`, shipped as `BCU-Licence.txt` / `BCU-NOTICE.txt`. Changed files are listed in
  [Documentation/BCU_Origin.md](Documentation/BCU_Origin.md) and marked in their headers.
- **ObjectListView** (bundled by BCU, used only by its `UniversalUninstaller.exe` helper) — GPL-3.0-or-later, © Phillip Piper.
- **es.exe** (Everything command line, bundled by BCU) — MIT, © voidtools.
- **Microsoft troubleshooters** (`Resources\*.diagcab`: "Program Install and Uninstall", shipped by BCU; "Show or hide updates") — © Microsoft, unmodified.
- **WPF-UI** — MIT, © lepo.co. **CommunityToolkit.Mvvm**, **Microsoft.Extensions.DependencyInjection** — MIT, © .NET Foundation.

See also [NOTICE](NOTICE).
