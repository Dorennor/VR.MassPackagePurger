using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    /// <summary>
    /// How a folder or key name is matched to an app. A wrong match here means deleting someone else's files.
    /// </summary>
    public class NameMatcherTests
    {
        [TestCase("Notepad++", "Notepad++ Team", "Notepad++", 0)]
        [TestCase("Some App Pro", "Contoso", "SOME_APP_PRO", 0)]
        [TestCase("Contoso Photo Studio", "Contoso", "Photo Studio", 0)]
        [TestCase("Visual Studio Code", "Microsoft Corporation", "Visual Studio Code Insiders", 2)]
        [TestCase("Visual Studio Code", "Microsoft Corporation", "VisualStudioCodeInsiders", null)]
        [TestCase("Ixion", "Bulwark Studios", "IxionSaves", 2)]
        // Part of a word, or a word every app may use: Firefox and Mp3tag have such keys too
        [TestCase("BCUninstaller", "Marcin Szeniak", "Installer", null)]
        [TestCase("BCUninstaller", "Marcin Szeniak", "Install", null)]
        [TestCase("Contoso Installer", "Fabrikam", "Installer", null)]
        [TestCase("GitHub Desktop", "GitHub, Inc.", "Desktop", null)]
        // Too short to mean anything
        [TestCase("7-Zip", "Igor Pavlov", "7z", null)]
        [TestCase("Firefox", "Mozilla", "Discord", null)]
        public void Distance(string app, string publisher, string itemName, int? expected)
        {
            Assert.That(NameMatcher.GetDistance(TestApps.Create(app, publisher), itemName), Is.EqualTo(expected));
        }

        [TestCase("Adobe", true)]
        [TestCase("AIR", false)]
        public void PublisherNameIsNotTheApp(string itemName, bool expected)
        {
            Assert.That(NameMatcher.IsPublisherName(TestApps.Create("Adobe AIR", "Adobe Systems"), itemName), Is.EqualTo(expected));
        }
    }
}
