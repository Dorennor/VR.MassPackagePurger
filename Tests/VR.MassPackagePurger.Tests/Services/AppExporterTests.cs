using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Services;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppExporterTests
    {
        [Test]
        public void BatchScriptPrefersQuietCommands()
        {
            var quiet = CreateApp("A", uninstall: @"""C:\A\unins.exe""", quiet: @"""C:\A\unins.exe"" /S");
            var loud = CreateApp("B", uninstall: @"""C:\B\unins.exe""");
            var none = CreateApp("C");

            var lines = new AppExporter().CreateBatchScript([quiet, loud, none]);

            Assert.That(lines, Is.EqualTo((string[])
            [
                "@echo off",
                "echo Mass Package Purger generated batch uninstall script",
                @"""C:\A\unins.exe"" /S",
                @"""C:\B\unins.exe""",
                "pause",
                "exit",
            ]));
        }

        [Test]
        public void CsvQuotesValuesWithCommasAndQuotes()
        {
            var app = CreateApp("Tool, \"Pro\"", uninstall: "x");

            var lines = AppExporter.ToCsv([app]).Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

            Assert.Multiple(() =>
            {
                Assert.That(lines[0], Does.StartWith("Name,Publisher,Version"));
                Assert.That(lines[1], Does.StartWith("\"Tool, \"\"Pro\"\"\",Pub,"));
            });
        }

        [Test]
        public void StoreScriptOnlyHasStoreApps()
        {
            var store = CreateApp("Store app", kind: UninstallerType.StoreApp, comment: "Some.Package_1.0_x64__abc");
            var other = CreateApp("Other");

            var lines = new AppExporter().CreateStoreRemoveScript([store, other]);

            Assert.That(lines, Is.EqualTo((string[])["Remove-AppxPackage -package Some.Package_1.0_x64__abc -confirm:$false"]));
        }

        [Test]
        public void XmlExportUsesBcuFormat()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xml");

            try
            {
                new AppExporter().ExportData([CreateApp("Xml app", uninstall: "x")], path);

                Assert.That(File.ReadAllText(path), Does.Contain("Xml app"));
            }
            finally
            {
                File.Delete(path);
            }
        }

        private static InstalledApp CreateApp(
            string name,
            string uninstall = "",
            string quiet = "",
            UninstallerType kind = UninstallerType.Unknown,
            string comment = "")
        {
            var entry = new AppEntry
            {
                DisplayName = name,
                UninstallString = uninstall,
                QuietUninstallString = quiet,
                UninstallerKind = kind,
                Comment = comment,
            };

            return new InstalledApp(entry)
            {
                Name = name,
                Publisher = "Pub",
                UninstallString = uninstall,
                Source = AppSource.Registry,
            };
        }
    }
}