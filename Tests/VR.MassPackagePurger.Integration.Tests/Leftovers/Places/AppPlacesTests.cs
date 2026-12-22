using System.Buffers.Binary;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Places;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Places
{
    public class AppPlacesTests
    {
        private static readonly DataRoots Roots = new(@"R:\Roaming", @"R:\Local", @"R:\LocalLow", @"R:\Common");

        [Test]
        public void UnityGameNamesItsFolderAndKey()
        {
            using var place = new LeftoverTestPlace();
            File.WriteAllText(place.AddFile(@"Game\Ixion_Data\app.info"), "BulwarkStudios\nIxion");

            var places = Read(place, "Game");

            Assert.That(places, Is.EqualTo((AppPlace[])
            [
                new(@"R:\LocalLow\BulwarkStudios\Ixion", PlaceSource.App, true),
                new(@"HKEY_CURRENT_USER\SOFTWARE\BulwarkStudios\Ixion", PlaceSource.App, true),
            ]));
        }

        [TestCase("..\nIxion")]
        [TestCase("Bulwark\\Studios\nIxion")]
        [TestCase("BulwarkStudios\n")]
        [TestCase("")]
        public void DamagedInfoSaysNothing(string info)
        {
            using var place = new LeftoverTestPlace();
            File.WriteAllText(place.AddFile(@"Game\Ixion_Data\app.info"), info);

            Assert.That(Read(place, "Game"), Is.Empty);
        }

        [Test]
        public void ElectronAppIsReadFromItsArchive()
        {
            using var place = new LeftoverTestPlace();
            File.WriteAllBytes(place.AddFile(@"App\app-1.2.0\resources\app.asar"), CreateArchive("""{"name":"studio-desktop","productName":"Studio"}"""));
            File.WriteAllText(place.AddFile(@"App\app-1.2.0\resources\app-update.yml"), "provider: github\nupdaterCacheDirName: 'studio-updater'\n");

            Assert.That(Read(place, "App").Select(found => found.Path), Is.EqualTo((string[])[@"R:\Roaming\Studio", @"R:\Local\studio-updater"]));
        }

        [Test]
        public void DamagedArchiveSaysNothing()
        {
            using var place = new LeftoverTestPlace();
            File.WriteAllBytes(place.AddFile(@"App\resources\app.asar"), [4, 0, 0, 0, 255, 255, 255, 127, 0, 0, 0, 0, 255, 255, 0, 0, 1]);

            Assert.That(Read(place, "App"), Is.Empty);
        }

        [Test]
        public void InnoLogGivesFoldersFilesAndKeys()
        {
            using var place = new LeftoverTestPlace();
            var log = place.AddFile("unins000.dat");
            File.WriteAllBytes(log, CreateInnoLog(
                (0x81, 0x22, @"\\?\C:\Data\Studio"),
                (0x82, 0x800, @"C:\Data\Studio.ini"),
                (0x80, 0, "notepad.exe"),
                (0x88, 0x81000002, @"Software\Contoso\Studio"),
                (0x86, 0x80000002, @"Software\Contoso\Old"),
                (0x86, 0x80000001, @"Software\Contoso\User")));

            Assert.That(InnoUninstallLog.Read(log), Is.EqualTo((string[])
            [
                @"C:\Data\Studio", @"C:\Data\Studio.ini", @"HKEY_LOCAL_MACHINE\Software\Contoso\Studio", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Contoso\Old",
                @"HKEY_CURRENT_USER\Software\Contoso\User",
            ]));
        }

        [Test]
        public void OnlyPlacesOutsideOfTheAppsFolderCount()
        {
            using var place = new LeftoverTestPlace();
            File.WriteAllBytes(place.AddFile(@"Studio\unins000.dat"), CreateInnoLog(
                (0x81, 0x22, Path.Combine(place.Folder, "Studio", "Plugins")),
                (0x81, 0x22, @"C:\Made up\Studio data"),
                (0x82, 0, @"C:\Made up\Studio data\a.txt"),
                (0x82, 0, Path.Combine(Environment.SystemDirectory, "studio.dll")),
                (0x81, 0x22, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)),
                (0x88, 0x81000002, @"Software\Classes\.txt\OpenWithProgIds"),
                (0x86, 0x81000002, @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Studio_is1")));

            var app = new LeftoverApp
            {
                Name = "Studio",
                ProductName = "Studio",
                InstallLocation = Path.Combine(place.Folder, "Studio"),
                UninstallerFile = Path.Combine(place.Folder, "Studio", "unins000.exe"),
            };

            Assert.That(Create().Read(app), Is.EqualTo((AppPlace[])[new(@"C:\Made up\Studio data", PlaceSource.Installer)]));
        }

        private static AppPlaces Create()
        {
            return new(Roots, NullLogger<AppPlaces>.Instance);
        }

        private static IReadOnlyList<AppPlace> Read(LeftoverTestPlace place, string folder)
        {
            return Create().ReadData(new() { Name = folder, ProductName = folder, InstallLocation = Path.Combine(place.Folder, folder) });
        }

        private static byte[] CreateArchive(string package)
        {
            var content = Encoding.UTF8.GetBytes(package);
            var json = Encoding.UTF8.GetBytes($$$$"""{"files":{"index.js":{"size":3,"offset":"0"},"package.json":{"size":{{{{content.Length}}}},"offset":"3"}}}""");
            var padding = (4 - json.Length % 4) % 4;
            var prefix = new byte[16];
            BinaryPrimitives.WriteInt32LittleEndian(prefix, 4);
            BinaryPrimitives.WriteInt32LittleEndian(prefix.AsSpan(4), json.Length + padding + 8);
            BinaryPrimitives.WriteInt32LittleEndian(prefix.AsSpan(8), json.Length + padding + 4);
            BinaryPrimitives.WriteInt32LittleEndian(prefix.AsSpan(12), json.Length);

            return [.. prefix, .. json, .. new byte[padding], .. "abc"u8, .. content];
        }

        private static byte[] CreateInnoLog(params (int Type, uint Extra, string Text)[] records)
        {
            using var data = new MemoryStream();
            using var writer = new BinaryWriter(data);

            foreach (var (type, extra, text) in records)
            {
                var bytes = Encoding.Unicode.GetBytes(text);
                writer.Write((ushort)type);
                writer.Write(extra);
                writer.Write(bytes.Length + 6);
                writer.Write((byte)0xFE);
                writer.Write(-bytes.Length);
                writer.Write(bytes);
                writer.Write((byte)0xFF);
            }

            var header = new byte[448];
            Encoding.ASCII.GetBytes("Inno Setup Uninstall Log (b) 64-bit").CopyTo(header, 0);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(324), records.Length);
            var block = new byte[12];
            BinaryPrimitives.WriteUInt32LittleEndian(block, (uint)data.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(4), ~(uint)data.Length);

            return [.. header, .. block, .. data.ToArray()];
        }
    }
}
