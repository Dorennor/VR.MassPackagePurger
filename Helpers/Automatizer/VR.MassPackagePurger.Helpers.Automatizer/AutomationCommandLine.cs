/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the command line apart from the automation.
*/


using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// <c>UninstallerAutomatizer.exe Nsis [/K] uninstall command</c> (/K: end the uninstaller when the automation fails),
    /// or <c>/d</c> to wait for processes named by the core.
    /// </summary>
    internal sealed class AutomationCommandLine
    {
        private const string NsisType = "Nsis";

        private AutomationCommandLine()
        {
        }

        public bool IsDaemon { get; private init; }

        public bool KillOnFail { get; private init; }

        public string Target { get; private init; } = string.Empty;

        /// <summary>
        /// Why the arguments can't be used; empty when they can.
        /// </summary>
        public string Error { get; private init; } = string.Empty;

        public static AutomationCommandLine Parse(IReadOnlyList<string> args, ITextProvider texts)
        {
            if (args.Count == 1 && args[0].Equals("/d", StringComparison.OrdinalIgnoreCase))
                return new() { IsDaemon = true };

            if (args.Count < 2)
                return new() { Error = texts.Get("Automation_BadArguments") };

            if (args[0] != NsisType)
                return new() { Error = string.Format(texts.Get("Automation_NotSupported"), args[0]) };

            var killOnFail = args[1].Equals("/k", StringComparison.OrdinalIgnoreCase);
            var skipped = 1;

            if (killOnFail)
                skipped = 2;

            var target = string.Join(' ', args.Skip(skipped));

            if (!TargetExists(target))
                return new() { Error = string.Format(texts.Get("Automation_NotFound"), target) };

            return new() { KillOnFail = killOnFail, Target = target };
        }

        private static bool TargetExists(string target)
        {
            return ProgramCommand.TryParse(target, out var command) && File.Exists(command.FileName);
        }
    }
}
