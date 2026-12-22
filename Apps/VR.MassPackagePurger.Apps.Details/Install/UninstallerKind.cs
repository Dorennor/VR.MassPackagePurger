/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Apps.Details.Install
{
    internal sealed partial class UninstallerKind : IAppDetail
    {
        private const int BufferSize = 1024 * 1024;

        public bool IsNeeded(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.Unknown
                && !(string.IsNullOrEmpty(app.UninstallString) && string.IsNullOrEmpty(app.QuietUninstallString) && string.IsNullOrEmpty(app.InstallLocation));
        }

        public void Add(AppEntry app)
        {
            var command = app.UninstallString;

            if (string.IsNullOrEmpty(command))
                command = app.QuietUninstallString;

            // Without an uninstaller only deleting the folder is left
            if (string.IsNullOrEmpty(command))
                app.UninstallerKind = UninstallerType.SimpleDelete;
            else
                app.UninstallerKind = Detect(command);
        }

        public static UninstallerType Detect(string command)
        {
            // "C:\ProgramData\Package Cache\{33d1fd90-...}\vcredist_x86.exe" /uninstall
            if (UninstallCommand.IsWindowsInstaller(command) || (Contains(command, @"\Package Cache\{") && Contains(command, @"}\") && Contains(command, ".exe")))
                return UninstallerType.Msiexec;

            if (Contains(command, "sdbinst") && Contains(command, ".sdb"))
                return UninstallerType.SdbInst;

            if (Contains(command, @"InstallShield Installation Information\{"))
                return UninstallerType.InstallShield;

            if (Contains(command, "powershell.exe") || Contains(command, ".ps1"))
                return UninstallerType.PowerShell;

            if (ProgramCommand.TryParse(command, out var parsed) && Path.IsPathRooted(parsed.FileName) && File.Exists(parsed.FileName))
                return DetectByFile(parsed.FileName);

            return UninstallerType.Unknown;
        }

        private static UninstallerType DetectByFile(string file)
        {
            if (InnoSetupName().IsMatch(Path.GetFileNameWithoutExtension(file)) && File.Exists(Path.ChangeExtension(file, "dat")))
                return UninstallerType.InnoSetup;

            try
            {
                // Slow, but NSIS leaves no other trace
                if (HoldsText(file, "Nullsoft"u8))
                    return UninstallerType.Nsis;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.For(typeof(UninstallerKind)).LogDebug("{File} can't be read: {Reason}", file, ex.Message);
            }

            return UninstallerType.Unknown;
        }

        private static bool HoldsText(string file, ReadOnlySpan<byte> text)
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, FileOptions.SequentialScan);
            var buffer = new byte[BufferSize];
            var kept = 0;

            while (stream.Read(buffer, kept, buffer.Length - kept) is > 0 and var read)
            {
                var filled = kept + read;

                if (buffer.AsSpan(0, filled).IndexOf(text) >= 0)
                    return true;

                // The text may be split between two reads
                kept = Math.Min(text.Length - 1, filled);
                buffer.AsSpan(filled - kept, kept).CopyTo(buffer);
            }

            return false;
        }

        private static bool Contains(string command, string text)
        {
            return command.Contains(text, StringComparison.OrdinalIgnoreCase);
        }

        [GeneratedRegex(@"unins\d\d\d", RegexOptions.IgnoreCase)]
        private static partial Regex InnoSetupName();
    }
}
