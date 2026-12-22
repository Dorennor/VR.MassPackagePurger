using VR.MassPackagePurger.Cli;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Tests.Cli
{
    public class CliArgumentsTests
    {
        [Test]
        public void NoArgumentsOrQuestionMarkMeansHelp()
        {
            Assert.That(CliArguments.Parse([], out _)?.Command, Is.EqualTo(CliArguments.Help));
            Assert.That(CliArguments.Parse(["/?"], out _)?.Command, Is.EqualTo(CliArguments.Help));
        }

        [Test]
        public void UninstallReadsPathAndSwitches()
        {
            var options = CliArguments.Parse(["UNINSTALL", @"C:\lists\a.bcul", "/q", "/U", "/v", "--dry-run", "/J=good"], out var error);

            Assert.That(error, Is.Empty);
            Assert.That(options, Is.Not.Null);
            Assert.That(options!.Command, Is.EqualTo(CliArguments.Uninstall));
            Assert.That(options.Path, Is.EqualTo(@"C:\lists\a.bcul"));
            Assert.That(options.Quiet && options.Unattended && options.Verbose && options.DryRun, Is.True);
            Assert.That(options.JunkLevel, Is.EqualTo(LeftoverConfidence.Good));
        }

        [Test]
        public void JunkWithoutLevelIsVeryGoodAndUnknownIsEverything()
        {
            Assert.That(CliArguments.Parse(["uninstall", "a.bcul", "/J"], out _)?.JunkLevel, Is.EqualTo(LeftoverConfidence.VeryGood));
            Assert.That(CliArguments.Parse(["uninstall", "a.bcul", "/J=Unknown"], out _)?.JunkLevel, Is.EqualTo(LeftoverConfidence.Bad));
        }

        [Test]
        public void FormatAcceptsBothSpellings()
        {
            Assert.That(CliArguments.Parse(["list", "/F=JSON"], out _)?.Format, Is.EqualTo("json"));
            Assert.That(CliArguments.Parse(["list", "--format=xml"], out _)?.Format, Is.EqualTo("xml"));
        }

        [TestCase("frobnicate")]
        [TestCase("uninstall")]
        [TestCase("export", "/F=yaml")]
        [TestCase("uninstall", "a.bcul", "/J=Great")]
        [TestCase("list", "/X")]
        [TestCase("export", "a.xml", "b.xml")]
        [TestCase("list", "a.xml")]
        public void MistakesAreReported(params string[] args)
        {
            var options = CliArguments.Parse(args, out var error);

            Assert.That(options, Is.Null);
            Assert.That(error, Is.Not.Empty);
        }
    }
}