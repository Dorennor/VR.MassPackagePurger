using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// A parsed BCU-console command line.
    /// </summary>
    public sealed record CliOptions
    {
        public required string Command { get; init; }

        /// <summary>
        /// The .bcul list (uninstall) or the output file (export).
        /// </summary>
        public string? Path { get; init; }

        /// <summary>
        /// /Q: quiet uninstallers wherever possible.
        /// </summary>
        public bool Quiet { get; init; }

        /// <summary>
        /// /U: no confirmation questions.
        /// </summary>
        public bool Unattended { get; init; }

        /// <summary>
        /// /V: show what is going on.
        /// </summary>
        public bool Verbose { get; init; }

        /// <summary>
        /// /N or --dry-run: simulate, change nothing.
        /// </summary>
        public bool DryRun { get; init; }

        /// <summary>
        /// /J[=level]: remove leftovers of at least this confidence after uninstalling.
        /// </summary>
        public LeftoverConfidence? JunkLevel { get; init; }

        /// <summary>
        /// /F=json|xml or --format=: serialized output (list) or file format (export).
        /// </summary>
        public string? Format { get; init; }
    }
}