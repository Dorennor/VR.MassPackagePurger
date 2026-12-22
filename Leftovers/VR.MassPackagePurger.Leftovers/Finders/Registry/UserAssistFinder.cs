/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// How often the user started the app's programs, for the Start menu. The names are paths in ROT13, a leading id
    /// standing for a folder Windows knows.
    /// </summary>
    internal sealed class UserAssistFinder : PathValueFinder
    {
        private const int AlphabetLength = 26;

        public UserAssistFinder(IReadOnlyList<string> keys)
            : base(keys)
        {
        }

        /// <summary>
        /// Programs and shortcuts.
        /// </summary>
        public static IReadOnlyList<string> DefaultKeys =>
        [
            .. new[] { "{CEBFF5CD-ACE2-4F4F-9178-9926F41749EA}", "{F4E57C4B-2036-45F0-A9AB-443BCFE33D9F}" }
                .Select(id => $@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\UserAssist\{id}\Count"),
        ];

        public override LeftoverCategory Category => LeftoverCategory.UserAssist;

        protected override bool IsNameEncoded => true;

        protected override string GetPath(RegistryKey key, string valueName)
        {
            var path = Decode(valueName);
            var idEnd = path.IndexOf('}') + 1;

            if (idEnd > 0 && Guid.TryParse(path[..idEnd], out var folder))
                return WindowsFolders.TryGet(folder) + path[idEnd..];

            return path;
        }

        internal static string Decode(string text)
        {
            return string.Concat(text.Select(Rotate));
        }

        private static char Rotate(char character)
        {
            if (!char.IsAsciiLetter(character))
                return character;

            var first = 'a';

            if (char.IsAsciiLetterUpper(character))
                first = 'A';

            return (char)((character - first + AlphabetLength / 2) % AlphabetLength + first);
        }
    }
}
