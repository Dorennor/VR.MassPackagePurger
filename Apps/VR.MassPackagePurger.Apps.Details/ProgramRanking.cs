/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Apps.Details
{
    public static class ProgramRanking
    {
        /// <summary>
        /// The most likely main program first: the closest name, uninstallers and crash reporters last.
        /// </summary>
        public static IEnumerable<FileInfo> Sort(IEnumerable<FileInfo> programs, string appName)
        {
            return programs.OrderBy(file => TextDistance.Measure(file.Name, appName, 3) + GetPenalty(file.Name, appName));
        }

        private static int GetPenalty(string fileName, string appName)
        {
            if (fileName.Equals("uninstaller.exe", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("uninstall.exe", StringComparison.OrdinalIgnoreCase)
                || Contains(fileName, "unins00"))
                return 20;

            if (IsOnlyInFile("report") || IsOnlyInFile("crash"))
                return 10;

            if (Contains(fileName, "uninsta"))
                return 4;

            if (Contains(fileName, "unins"))
                return 2;

            return 0;

            bool IsOnlyInFile(string word)
            {
                return Contains(fileName, word) && !Contains(appName, word);
            }
        }

        private static bool Contains(string text, string word)
        {
            return text.Contains(word, StringComparison.OrdinalIgnoreCase);
        }
    }
}
