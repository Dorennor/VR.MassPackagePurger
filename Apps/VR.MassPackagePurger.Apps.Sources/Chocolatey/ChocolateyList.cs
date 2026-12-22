/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.RegularExpressions;

namespace VR.MassPackagePurger.Apps.Sources.Chocolatey
{
    /// <summary>
    /// Reads the text of "choco list --detail": a line "name version" per package, its details below, one space indented.
    /// </summary>
    internal static partial class ChocolateyList
    {
        public static IReadOnlyList<ChocolateyPackage> Parse(string output)
        {
            var headers = Header().Matches(output);
            var packages = new List<ChocolateyPackage>(headers.Count);

            for (var i = 0; i < headers.Count; i++)
            {
                var end = output.Length;

                if (i + 1 < headers.Count)
                    end = headers[i + 1].Index;

                var details = ReadDetails(output[headers[i].Index..end]);
                packages.Add(new(headers[i].Groups["name"].Value, headers[i].Groups["version"].Value, details));
            }

            return packages;
        }

        private static Dictionary<string, string> ReadDetails(string text)
        {
            var details = new Dictionary<string, string>();

            foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                // Two spaces: the text of a description
                if (line.Length < 3 || line[0] != ' ' || line[1] == ' ')
                    continue;

                foreach (var part in line.Trim().Split(" | "))
                {
                    var separator = part.IndexOf(": ", StringComparison.Ordinal);

                    if (separator > 0)
                        details.TryAdd(part[..separator], part[(separator + 2)..].Trim());
                }
            }

            return details;
        }

        [GeneratedRegex(@"^(?<name>\w\S*) (?<version>[^\r\n]+)(?=\r?\n Title:)", RegexOptions.Multiline)]
        private static partial Regex Header();
    }
}
