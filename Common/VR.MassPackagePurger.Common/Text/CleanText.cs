/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text;

namespace VR.MassPackagePurger.Common.Text
{
    public static class CleanText
    {
        /// <summary>
        /// Composed characters, "?" for what is no character at all (broken registry values): safe to compare and to show.
        /// </summary>
        public static string Normalize(string text)
        {
            if (IsAscii(text))
                return text;

            var clean = new StringBuilder(text.Length);

            for (var index = 0; index < text.Length;)
            {
                if (Rune.TryGetRuneAt(text, index, out var rune))
                {
                    if (IsCharacter(rune.Value))
                        clean.Append(rune.ToString());
                    else
                        clean.Append('?');

                    index += rune.Utf16SequenceLength;
                }
                else
                {
                    clean.Append('?');
                    index++;
                }
            }

            return clean.ToString().Normalize();
        }

        /// <summary>
        /// Without the characters XML does not allow.
        /// </summary>
        public static string ForXml(string text)
        {
            var clean = new StringBuilder(text.Length);

            foreach (var rune in text.EnumerateRunes())
            {
                if (rune.Value is '\t' or '\n' or '\r' or (>= 0x20 and <= 0xFFFD) or >= 0x10000)
                    clean.Append(rune.ToString());
            }

            return clean.ToString();
        }

        private static bool IsAscii(string text)
        {
            return text.All(char.IsAscii);
        }

        /// <summary>
        /// Unicode reserves U+FDD0 to U+FDEF and the last two of each plane: they never stand for anything.
        /// </summary>
        private static bool IsCharacter(int value)
        {
            return value is < 0xFDD0 or > 0xFDEF && (value & 0xFFFE) != 0xFFFE;
        }
    }
}
