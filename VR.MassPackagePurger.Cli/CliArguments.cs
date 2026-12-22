using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// BCU-console's command line: a verb, an optional path, then switches (case-insensitive).
    /// </summary>
    public static class CliArguments
    {
        public const string Help = "help";
        public const string List = "list";
        public const string Export = "export";
        public const string Uninstall = "uninstall";

        /// <summary>
        /// Parses the arguments; on a mistake returns null and says why in <paramref name="error"/>.
        /// </summary>
        public static CliOptions? Parse(IReadOnlyList<string> args, out string error)
        {
            error = string.Empty;

            if (args.Count == 0 || args[0] is "/?" or "-?" || args[0].Equals(Help, StringComparison.OrdinalIgnoreCase))
                return new CliOptions { Command = Help };

            var command = args[0].ToLowerInvariant();

            if (command is not (List or Export or Uninstall))
            {
                error = $"Invalid command \"{args[0]}\".";

                return null;
            }

            string? path = null;
            var quiet = false;
            var unattended = false;
            var verbose = false;
            var dryRun = false;
            LeftoverConfidence? junk = null;
            string? format = null;

            foreach (var arg in args.Skip(1))
            {
                if (!arg.StartsWith('/') && !arg.StartsWith("--", StringComparison.Ordinal))
                {
                    if (path is not null)
                    {
                        error = $"Unexpected argument \"{arg}\".";

                        return null;
                    }

                    path = arg;

                    continue;
                }

                var (name, value) = SplitSwitch(arg);

                switch (name)
                {
                    case "/q":
                        quiet = true;
                        break;

                    case "/u":
                        unattended = true;
                        break;

                    case "/v":
                        verbose = true;
                        break;

                    case "/n":
                    case "--dry-run":
                        dryRun = true;
                        break;

                    case "/j":
                        junk = ParseJunkLevel(value, out error);

                        if (error.Length > 0)
                            return null;

                        break;

                    case "/f":
                    case "--format":
                        format = value?.ToLowerInvariant();

                        if (format is not ("json" or "xml"))
                        {
                            error = $"Unsupported format \"{value}\", valid formats are \"json\" and \"xml\".";

                            return null;
                        }

                        break;

                    default:
                        error = $"Unknown switch \"{arg}\".";

                        return null;
                }
            }

            if (command == List && path is not null)
            {
                error = $"Unexpected argument \"{path}\".";

                return null;
            }

            if (command is Export or Uninstall && string.IsNullOrWhiteSpace(path))
            {
                error = $"The {command} command needs a file name.";

                return null;
            }

            return new CliOptions
            {
                Command = command,
                Path = path,
                Quiet = quiet,
                Unattended = unattended,
                Verbose = verbose,
                DryRun = dryRun,
                JunkLevel = junk,
                Format = format,
            };
        }

        private static (string Name, string? Value) SplitSwitch(string arg)
        {
            var separator = arg.IndexOf('=', StringComparison.Ordinal);

            if (separator < 0)
                return (arg.ToLowerInvariant(), null);

            return (arg[..separator].ToLowerInvariant(), arg[(separator + 1)..]);
        }

        /// <summary>
        /// BCU levels: VeryGood (default), Good, Questionable, Bad, Unknown (= everything, like Bad here).
        /// </summary>
        private static LeftoverConfidence? ParseJunkLevel(string? value, out string error)
        {
            error = string.Empty;

            if (string.IsNullOrEmpty(value))
                return LeftoverConfidence.VeryGood;

            if (value.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                return LeftoverConfidence.Bad;

            if (Enum.TryParse<LeftoverConfidence>(value, true, out var level) && Enum.IsDefined(level))
                return level;

            error = $"Invalid junk confidence level \"{value}\". Valid levels are: VeryGood, Good, Questionable, Bad, Unknown.";

            return null;
        }
    }
}