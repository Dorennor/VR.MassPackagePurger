using System.ComponentModel;
using System.Diagnostics;

using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    public class ProcessInspector : IProcessInspector
    {
        public Task<IReadOnlyList<RunningProcess>> FindAsync(IReadOnlyList<string> folders, bool skipSteam)
        {
            return Task.Run<IReadOnlyList<RunningProcess>>(() => Find(folders, skipSteam));
        }

        public bool Close(int processId)
        {
            try
            {
                using var process = Process.GetProcessById(processId);

                return process.CloseMainWindow();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                return false;
            }
        }

        public void Kill(int processId)
        {
            try
            {
                using var process = Process.GetProcessById(processId);
                process.Kill(true);
            }
            catch (ArgumentException)
            {
                // Already gone.
            }
        }

        private static List<RunningProcess> Find(IReadOnlyList<string> folders, bool skipSteam)
        {
            var filters = folders
                .Where(folder => !string.IsNullOrWhiteSpace(folder) && Path.IsPathRooted(folder))
                .Select(folder => Path.TrimEndingDirectorySeparator(folder.Trim().Trim('"')))
                .Where(folder => folder.Length > 3)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var result = new List<RunningProcess>();

            if (filters.Count == 0)
                return result;

            var system = Environment.GetFolderPath(Environment.SpecialFolder.System);

            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    if (process.Id == Environment.ProcessId || process.Id <= 4)
                        continue;

                    if (skipSteam && process.ProcessName.Equals("steam", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (TryMatch(process, filters, system) is { } match)
                        result.Add(match);
                }
            }

            return [.. result.OrderBy(process => process.Name, StringComparer.CurrentCultureIgnoreCase)];
        }

        private static RunningProcess? TryMatch(Process process, List<string> filters, string system)
        {
            try
            {
                if (process.HasExited || process.MainModule?.FileName is not { Length: > 0 } path)
                    return null;

                if (path.StartsWith(system, StringComparison.OrdinalIgnoreCase))
                    return null;

                var files = process.Modules.Cast<ProcessModule>().Select(module => module.FileName).Prepend(path);

                if (!files.Any(file => !string.IsNullOrEmpty(file) && filters.Any(filter => TargetFolders.IsInside(filter, file))))
                    return null;

                return new(process.Id, process.ProcessName, path, process.MainWindowTitle);
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException or UnauthorizedAccessException)
            {
                // Protected or already gone: BCU ignores these too.
                return null;
            }
        }
    }
}