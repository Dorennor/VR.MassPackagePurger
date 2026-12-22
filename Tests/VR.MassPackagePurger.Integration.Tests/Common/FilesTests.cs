using System.Drawing;
using System.Globalization;
using System.Xml.Serialization;

using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    public class FilesTests
    {
        [TestCase(0, "")]
        [TestCase(1021, "1021 KB")]
        [TestCase(1536, "1.5 MB")]
        [TestCase(5L * 1024 * 1024 * 1024 * 1024, "5120 TB")]
        [SetCulture("en-US")]
        [SetUICulture("en-US")]
        public void SizeAsText(long kilobytes, string expected)
        {
            Assert.That(FileSize.FromKilobytes(kilobytes).ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void SizeInXmlIsTheNumberOfKilobytes()
        {
            var serializer = new XmlSerializer(typeof(FileSize));
            using var writer = new StringWriter(CultureInfo.InvariantCulture);
            serializer.Serialize(writer, FileSize.FromKilobytes(2048));
            using var reader = new StringReader(writer.ToString());

            Assert.Multiple(() =>
            {
                Assert.That(writer.ToString(), Does.Contain(">2048<"));
                Assert.That(serializer.Deserialize(reader), Is.EqualTo(FileSize.FromKilobytes(2048)));
            });
        }

        [Test]
        public void MachineOfAProgram()
        {
            Assert.That(ProgramFile.GetMachine(Path.Combine(Environment.SystemDirectory, "reg.exe")), Is.EqualTo(MachineType.X64));
        }

        [Test]
        public void MachineOfAnotherFileIsUnknown()
        {
            var path = Path.GetTempFileName();

            try
            {
                File.WriteAllText(path, "This is no program.");

                Assert.That(ProgramFile.GetMachine(path), Is.EqualTo(MachineType.Unknown));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestCase(48)]
        [TestCase(300)]
        public void IconOfAPicture(int size)
        {
            using var picture = new Bitmap(size, size);
            picture.SetPixel(1, 1, Color.Red);
            using var icon = IconFile.FromImage(picture);
            using var shown = icon.ToBitmap();

            Assert.Multiple(() =>
            {
                Assert.That(shown.Width, Is.EqualTo(size));
                Assert.That(shown.GetPixel(1, 1).ToArgb(), Is.EqualTo(Color.Red.ToArgb()));
            });
        }

        [TestCase(".exe", true)]
        [TestCase(".DLL", true)]
        [TestCase(".ps1", true)]
        [TestCase(".txt", false)]
        [TestCase("", false)]
        public void ProgramFileTypeByExtension(string extension, bool expected)
        {
            Assert.That(ProgramFileTypes.Contains(extension), Is.EqualTo(expected));
        }
    }
}
