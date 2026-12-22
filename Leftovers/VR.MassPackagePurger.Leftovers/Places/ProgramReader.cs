using System.Diagnostics;

using VR.MassPackagePurger.Common.Text;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// The usual places of the company and product named in the app's programs: "AppData\Company\Product".
    /// </summary>
    internal static class ProgramReader
    {
        private const int MaxPrograms = 3;

        public static IEnumerable<AppPlace> Read(LeftoverApp app, DataRoots roots)
        {
            foreach (var program in app.Executables.Where(File.Exists).Take(MaxPrograms))
            {
                var info = FileVersionInfo.GetVersionInfo(program);
                var company = info.CompanyName?.Trim();
                var product = NameText.WithoutVersion(info.ProductName);

                if (!PlaceName.IsUsable(company))
                    continue;

                // .NET keeps the settings of "Studio.exe" in "Company\Studio.exe_Url_(letters)"
                foreach (var settings in FindSettings(Path.Combine(roots.Local, company!), Path.GetFileName(program)))
                    yield return new(settings, PlaceSource.App);

                if (!PlaceName.IsUsable(product) || NameKey.AreEqual(company, product))
                    continue;

                foreach (var root in new[] { roots.Roaming, roots.Local, roots.LocalLow, roots.Common })
                    yield return new(Path.Combine(root, company!, product), PlaceSource.Programs);

                foreach (var root in new[] { @"HKEY_CURRENT_USER\SOFTWARE", @"HKEY_LOCAL_MACHINE\SOFTWARE", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node" })
                    yield return new($@"{root}\{company}\{product}", PlaceSource.Programs);
            }
        }

        private static IEnumerable<string> FindSettings(string companyFolder, string program)
        {
            if (!Directory.Exists(companyFolder))
                return [];

            return new[] { "_Url_*", "_StrongName_*", "_Path_*" }.SelectMany(ending => Directory.EnumerateDirectories(companyFolder, program + ending));
        }
    }
}
