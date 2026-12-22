/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers
{
    public sealed class RegistryValueLeftover : Leftover
    {
        public RegistryValueLeftover(string keyPath, string valueName, LeftoverApp? app, LeftoverCategory category)
            : base(app, category)
        {
            this.KeyPath = keyPath;
            this.ValueName = valueName;
        }

        public string KeyPath { get; }

        public string ValueName { get; }

        /// <summary>
        /// A readable name when <see cref="ValueName"/> is encoded.
        /// </summary>
        public string? DisplayName { get; init; }

        public override LeftoverKind Kind => LeftoverKind.RegistryValue;

        public override string Location => $"{this.KeyPath} => {this.DisplayName ?? this.ValueName}";
    }
}
