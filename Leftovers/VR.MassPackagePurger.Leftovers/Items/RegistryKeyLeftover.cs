/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers
{
    public sealed class RegistryKeyLeftover : Leftover
    {
        public RegistryKeyLeftover(string keyPath, LeftoverApp? app, LeftoverCategory category)
            : base(app, category)
        {
            this.KeyPath = keyPath;
        }

        /// <summary>
        /// Full path with the root, as in <see cref="Microsoft.Win32.RegistryKey.Name"/>.
        /// </summary>
        public string KeyPath { get; }

        public override LeftoverKind Kind => LeftoverKind.RegistryKey;

        public override string Location => this.KeyPath;
    }
}
