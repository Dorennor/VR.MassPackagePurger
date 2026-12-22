/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// A command that finishes the removal; "removing" it runs it.
    /// </summary>
    public sealed class CommandLeftover : Leftover
    {
        public CommandLeftover(ProgramCommand command, LeftoverApp? app)
            : base(app, LeftoverCategory.CleanupCommand)
        {
            this.Command = command;
        }

        public ProgramCommand Command { get; }

        public override LeftoverKind Kind => LeftoverKind.Command;

        public override string Location => this.Command.ToString();
    }
}
