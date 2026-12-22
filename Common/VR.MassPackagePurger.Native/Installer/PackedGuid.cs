/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Native.Installer
{
    /// <summary>
    /// Windows Installer names its registry keys with "packed" ids: 32 hex digits, each part of the id written backwards.
    /// </summary>
    public static class PackedGuid
    {
        private const int Length = 32;

        private static readonly int[] PartLengths = [8, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2];

        public static string Pack(Guid id)
        {
            return ReverseParts(id.ToString("N"));
        }

        public static bool TryUnpack(string packed, out Guid id)
        {
            id = Guid.Empty;

            return packed.Length == Length && Guid.TryParseExact(ReverseParts(packed), "N", out id);
        }

        private static string ReverseParts(string digits)
        {
            var result = digits.ToCharArray();
            var start = 0;

            foreach (var length in PartLengths)
            {
                Array.Reverse(result, start, length);
                start += length;
            }

            return new string(result);
        }
    }
}
