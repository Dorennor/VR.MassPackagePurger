/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers.Finders.Registry.Com
{
    /// <summary>
    /// A COM class or type library, put together from all places it is registered in.
    /// </summary>
    internal sealed class ComClass
    {
        public ComClass(string id)
        {
            this.Id = id;
        }

        public string Id { get; }

        /// <summary>
        /// Normalized. More than one when 32- and 64-bit programs get different files.
        /// </summary>
        public HashSet<string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Readable names such as "Contoso.Document.1".
        /// </summary>
        public HashSet<string> ProgIds { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Full paths of the interface keys it serves.
        /// </summary>
        public List<string> InterfaceKeys { get; } = [];
    }
}
