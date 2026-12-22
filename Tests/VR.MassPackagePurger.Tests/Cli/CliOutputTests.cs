using System.Text;

using VR.MassPackagePurger.Cli;

namespace VR.MassPackagePurger.Tests.Cli
{
    public class CliOutputTests
    {
        [TestCase("y", true)]
        [TestCase("Y ", true)]
        [TestCase("n", false)]
        [TestCase("yes please", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void Answer_IsRead(string? answer, bool confirmed)
        {
            Assert.That(CliOutput.IsYes(answer), Is.EqualTo(confirmed));
        }

        /// <summary>
        /// PowerShell sends these three bytes first on systems whose code page is UTF-8, while the console still reads its input
        /// in the old code page.
        /// </summary>
        [Test]
        public void ByteOrderMarkBeforeTheAnswer_IsSkipped()
        {
            using var input = new MemoryStream([0xEF, 0xBB, 0xBF, .. "y\r\nn\r\n"u8]);
            using var reader = CliOutput.CreateReader(input, Encoding.Latin1);

            Assert.Multiple(() =>
            {
                Assert.That(CliOutput.IsYes(reader.ReadLine()), Is.True);
                Assert.That(CliOutput.IsYes(reader.ReadLine()), Is.False);
            });
        }
    }
}
