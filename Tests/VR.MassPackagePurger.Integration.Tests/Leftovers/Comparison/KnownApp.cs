namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Comparison
{
    /// <summary>
    /// A real app with the places it is known to use: "Roaming/Company/App", or "Key/Company/App" below HKCU\Software.
    /// </summary>
    internal sealed record KnownApp(string Name, string Folder, IReadOnlyList<string> Places)
    {
        public string Publisher { get; init; } = string.Empty;

        public string? Version { get; init; }

        public string? Steam { get; init; }

        /// <summary>
        /// The name in the package.json of an Electron app.
        /// </summary>
        public string? Electron { get; init; }

        /// <summary>
        /// The folder named in its app-update.yml.
        /// </summary>
        public string? Updater { get; init; }
    }
}
