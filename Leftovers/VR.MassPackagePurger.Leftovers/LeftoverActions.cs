/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Native.Shell;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Leftovers
{
    internal sealed class LeftoverActions : ILeftoverActions
    {
        /// <summary>
        /// Windows limits a name to 255 characters; the rest is for the number and the extension.
        /// </summary>
        private const int LongestFileName = 200;

        /// <summary>
        /// ROOT\SOFTWARE\App: anything above belongs to more than an app.
        /// </summary>
        private const int FewestKeyParts = 3;

        private readonly IProcessRunner processes;
        private readonly IStartupDefinitions startupDefinitions;

        public LeftoverActions(IProcessRunner processes, IStartupDefinitions startupDefinitions)
        {
            this.processes = processes;
            this.startupDefinitions = startupDefinitions;
        }

        public void Backup(Leftover leftover, string directory)
        {
            switch (leftover)
            {
                case RegistryKeyLeftover key when RegistryPath.Exists(key.KeyPath):
                    this.ExportKey(key.KeyPath, GetFreePath(GetAppFolder(leftover, directory), key.KeyPath));

                    break;

                case RegistryValueLeftover value:
                    BackupValue(value, directory);

                    break;

                case StartupLeftover startup when startup.Entry.Exists():
                    startup.Entry.Backup(Directory.CreateDirectory(Path.Combine(GetAppFolder(leftover, directory), "Startup")).FullName);

                    break;
            }
        }

        public void Remove(Leftover leftover, bool permanently = false)
        {
            switch (leftover)
            {
                case FileSystemLeftover file:
                    RemoveFile(file.Item, permanently);

                    break;

                case RegistryKeyLeftover key:
                    RemoveKey(key.KeyPath);

                    break;

                case RegistryValueLeftover value:
                    using (var valueKey = RegistryPath.Open(value.KeyPath, true))
                        valueKey?.DeleteValue(value.ValueName, false);

                    break;

                case StartupLeftover startup:
                    if (startup.Entry.Exists())
                        startup.Entry.Delete();

                    break;

                case CommandLeftover command:
                    this.Run(command.Command);

                    break;
            }
        }

        public void Open(Leftover leftover)
        {
            switch (leftover)
            {
                case FileSystemLeftover file:
                    if (!Path.Exists(file.Location))
                        throw new FileNotFoundException(null, file.Location);

                    this.ShowInExplorer(file.Location);

                    break;

                case RegistryKeyLeftover key:
                    OpenKey(key.KeyPath);

                    break;

                case RegistryValueLeftover value:
                    OpenKey(value.KeyPath);

                    break;

                case StartupLeftover startup:
                    this.startupDefinitions.Open([startup.Entry]);

                    break;

                case CommandLeftover command:
                    this.ShowInExplorer(command.Command.FileName);

                    break;
            }
        }

        private static void BackupValue(RegistryValueLeftover value, string directory)
        {
            using var key = RegistryPath.Open(value.KeyPath);

            if (key is null || !key.GetValueNames().Contains(value.ValueName, StringComparer.OrdinalIgnoreCase))
                return;

            RegistryValueFile.Write(GetFreePath(GetAppFolder(value, directory), value.Location), key, value.ValueName);
        }

        private static void RemoveFile(FileSystemInfo item, bool permanently)
        {
            item.Refresh();

            if (!Path.Exists(item.FullName))
                return;

            var result = FileDeletion.Recycle(item.FullName);

            if (result == DeletionResult.NotRecyclable && permanently)
                result = FileDeletion.DeletePermanently(item.FullName);

            if (result == DeletionResult.NotRecyclable)
                throw new LeftoverRemovalException(LeftoverRemovalProblem.NoRecycleBin, item.FullName);

            if (result == DeletionResult.Failed)
                throw new LeftoverRemovalException(LeftoverRemovalProblem.StillThere, item.FullName);
        }

        private static void RemoveKey(string path)
        {
            if (path.Split('\\', StringSplitOptions.RemoveEmptyEntries).Length < FewestKeyParts)
                throw new InvalidOperationException($"The key belongs to more than one app: {path}");

            using var parent = RegistryPath.Open(RegistryPath.GetParent(path), true);
            parent?.DeleteSubKeyTree(RegistryPath.GetName(path), false);
        }

        private static void OpenKey(string path)
        {
            if (!RegistryPath.Exists(path))
                throw new IOException($"The key is gone or can't be read: {path}");

            RegistryEditor.Show(path);
        }

        private static string GetAppFolder(Leftover leftover, string directory)
        {
            var name = leftover.App?.Name ?? leftover.Category.ToString();

            return Directory.CreateDirectory(Path.Combine(directory, PathText.ToFileName(name).Trim())).FullName;
        }

        private static string GetFreePath(string folder, string name)
        {
            var fileName = PathText.ToFileName(name);

            if (fileName.Length > LongestFileName)
                fileName = fileName[..LongestFileName];

            var path = Path.Combine(folder, fileName + ".reg");

            for (var number = 2; File.Exists(path); number++)
                path = Path.Combine(folder, $"{fileName} ({number}).reg");

            return path;
        }

        private void ExportKey(string keyPath, string file)
        {
            var startInfo = new ProcessStartInfo(Path.Combine(WindowsFolders.SystemDirectory, "reg.exe"))
            {
                ArgumentList = { "export", keyPath, file, "/y" },
                CreateNoWindow = true,
                UseShellExecute = false,
            };

            using var process = this.processes.Start(startInfo) ?? throw new IOException("reg.exe did not start.");
            process.WaitForExit();

            if (process.ExitCode != 0 || !File.Exists(file))
                throw new IOException($"The key could not be backed up: {keyPath}");
        }

        private void Run(ProgramCommand command)
        {
            var startInfo = command.ToStartInfo();
            startInfo.WindowStyle = ProcessWindowStyle.Minimized;

            using var process = this.processes.Start(startInfo);

            if (process is null)
                return;

            process.WaitForExit();

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"The command ended with exit code {process.ExitCode}.");
        }

        private void ShowInExplorer(string path)
        {
            using var process = this.processes.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
    }
}