/*
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): paths compared by folder, not by text; an entry that runs
    from another app's folder is not matched by name.
*/

using System;
using System.Collections.Generic;
using System.Linq;

using Klocman.Tools;

using Microsoft.Win32.TaskScheduler;

using UninstallTools.Properties;
using UninstallTools.Startup.Browser;
using UninstallTools.Startup.Normal;
using UninstallTools.Startup.Service;
using UninstallTools.Startup.Task;

namespace UninstallTools.Startup
{
    public static class StartupManager
    {
        static StartupManager()
        {
            Factories = new Dictionary<string, Func<IEnumerable<StartupEntryBase>>>
            {
                { Localisation.StartupEntries, StartupEntryFactory.GetStartupItems },
                { Localisation.Startup_ShortName_Task, TaskEntryFactory.GetTaskStartupEntries },
                { Localisation.Startup_Shortname_BrowserHelper, BrowserEntryFactory.GetBrowserHelpers },
                { Localisation.Startup_ShortName_Service, ServiceEntryFactory.GetServiceEntries }
            };
        }

        public static Dictionary<string, Func<IEnumerable<StartupEntryBase>>> Factories { get; }

        private static bool IsInside(StartupEntryBase startup, string location)
        {
            // The plain comparison first: it is fast and rules out nearly everything
            return startup.CommandFilePath.StartsWith(location, StringComparison.OrdinalIgnoreCase)
                   && PathTools.SubPathIsInsideBasePath(location, startup.CommandFilePath, false, true);
        }

        /// <summary>
        /// Executables of a product family can carry the same product name, their folder tells them apart.
        /// </summary>
        private static bool RunsFromAnotherApp(StartupEntryBase startup, ApplicationUninstallerEntry uninstaller,
            IEnumerable<ApplicationUninstallerEntry> uninstallers)
        {
            if (startup.CommandFilePath == null || !uninstaller.IsInstallLocationValid() || IsInside(startup, uninstaller.InstallLocation))
                return false;

            return uninstallers.Any(e => e.IsInstallLocationValid() && IsInside(startup, e.InstallLocation)
                && !string.Equals(e.DisplayNameTrimmed, uninstaller.DisplayNameTrimmed, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Fill in the ApplicationUninstallerEntry.StartupEntries property with a list of related StartupEntry objects.
        /// Old data is not cleared, only overwritten if necessary.
        /// </summary>
        /// <param name="allUninstallerEntries">Uninstaller entries to assign to</param>
        /// <param name="allStartupEntries">Startup entries to assign</param>
        public static void AssignStartupEntries(IEnumerable<ApplicationUninstallerEntry> allUninstallerEntries,
            IEnumerable<StartupEntryBase> allStartupEntries)
        {
            //if (startupEntries == null || uninstallers == null)
            //    return;

            var startups = allStartupEntries.ToList();
            var uninstallers = allUninstallerEntries.ToList();

            if (startups.Count == 0)
                return;

            foreach (var uninstaller in uninstallers)
            {
                var positives = startups.Where(startup =>
                {
                    if (startup.ProgramNameTrimmed?.Equals(uninstaller.DisplayNameTrimmed, StringComparison.OrdinalIgnoreCase) == true
                        && !RunsFromAnotherApp(startup, uninstaller, uninstallers))
                        return true;

                    if (startup.CommandFilePath == null)
                        return false;

                    var instLoc = uninstaller.InstallLocation;
                    if (uninstaller.IsInstallLocationValid() && IsInside(startup, instLoc))
                    {
                        // Don't assign if there are any applications with more specific/deep install locations (same depth is fine)
                        var instLocations = uninstallers
                            .Where(e => e.IsInstallLocationValid())
                            .Select(e => e.InstallLocation)
                            .Where(i => IsInside(startup, i));

                        if (!instLocations.Any(i => i.Length > instLoc.Length))
                            return true;
                    }

                    var uninLoc = uninstaller.UninstallerLocation;
                    if (!string.IsNullOrEmpty(uninLoc) && IsInside(startup, uninLoc))
                    {
                        // Don't assign if there are any applications with more specific/deep install locations (same depth is fine)
                        var uninLocations = uninstallers
                            .Where(e => !string.IsNullOrEmpty(e.UninstallerLocation))
                            .Select(e => e.UninstallerLocation)
                            .Where(i => IsInside(startup, i));

                        if (!uninLocations.Any(i => i.Length > uninLoc.Length))
                            return true;
                    }

                    return false;
                }).ToList();

                if (positives.Count > 0)
                    uninstaller.StartupEntries = positives;
            }
        }

        /// <summary>
        /// Look for and return all of the startup items present on this computer.
        /// </summary>
        public static IEnumerable<StartupEntryBase> GetAllStartupItems()
        {
            return Factories.Values.Aggregate(Enumerable.Empty<StartupEntryBase>(),
                (result, factory) => result.Concat(factory()));
        }

        /// <summary>
        /// Open locations of the startup entries in respective applications. (regedit, win explorer, task scheduler)
        /// </summary>
        public static void OpenStartupEntryLocations(IEnumerable<StartupEntryBase> selection)
        {
            var startupEntryBases = selection as IList<StartupEntryBase> ?? selection.ToList();
            var regOpened = false;

            if (startupEntryBases.Any(x => x is TaskEntry))
                TaskService.Instance.StartSystemTaskSchedulerManager();

            var browserAddon = startupEntryBases.OfType<BrowserHelperEntry>().FirstOrDefault();
            if (browserAddon != null)
            {
                RegistryTools.OpenRegKeyInRegedit(browserAddon.FullLongName);
                regOpened = true;
            }

            foreach (var item in startupEntryBases)
            {
                if (item is StartupEntry s && s.IsRegKey)
                {
                    if (!regOpened)
                    {
                        RegistryTools.OpenRegKeyInRegedit(item.ParentLongName);
                        regOpened = true;
                    }
                }
                else if (!string.IsNullOrEmpty(item.FullLongName))
                    WindowsTools.OpenExplorerFocusedOnObject(item.FullLongName);
                else if (!string.IsNullOrEmpty(item.CommandFilePath))
                    WindowsTools.OpenExplorerFocusedOnObject(item.CommandFilePath);
            }
        }
    }
}