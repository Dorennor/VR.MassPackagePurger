/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security.Principal;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Installer;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// The app's key in the list of installed apps, and Windows Installer's keys of the product.
    /// </summary>
    internal sealed class UninstallerKeyFinder : ILeftoverFinder
    {
        private readonly IReadOnlyList<string> productKeys;

        /// <param name="productKeys">Keys with a subkey per product, named with its packed code.</param>
        public UninstallerKeyFinder(IReadOnlyList<string> productKeys)
        {
            this.productKeys = productKeys;
        }

        public static IReadOnlyList<string> DefaultProductKeys
        {
            get
            {
                const string classes = @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\Installer";
                const string userData = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData";

                // Products installed for all users are under the account of Windows itself
                const string allUsers = $@"{userData}\S-1-5-18";
                var keys = new List<string> { $@"{classes}\Products", $@"{classes}\Features", $@"{classes}\Patches", $@"{allUsers}\Products", $@"{allUsers}\Patches" };

                using var user = WindowsIdentity.GetCurrent();

                if (user.User is not { } id)
                    return keys;

                var data = $@"{userData}\{id.Value}";

                return [.. keys, $@"{data}\Products", $@"{data}\Patches", $@"{data}\Components"];
            }
        }

        public LeftoverCategory Category => LeftoverCategory.UninstallerKey;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return this.Find;
        }

        private IEnumerable<Leftover> Find(LeftoverApp app)
        {
            if (RegistryPath.Exists(app.RegistryPath))
                yield return this.Create(app, app.RegistryPath!, Scores.UninstallerKey);

            if (app.Installer != InstallerKind.WindowsInstaller || app.ProductCode == Guid.Empty)
                yield break;

            var packedCode = PackedGuid.Pack(app.ProductCode).ToUpperInvariant();

            foreach (var path in this.productKeys.Select(key => $"{key}\\{packedCode}").Where(RegistryPath.Exists))
                yield return this.Create(app, path, Scores.PointsToApp);
        }

        private RegistryKeyLeftover Create(LeftoverApp app, string path, ScoreRecord reason)
        {
            var leftover = new RegistryKeyLeftover(path, app, this.Category);
            leftover.Score.Add(reason);

            return leftover;
        }
    }
}