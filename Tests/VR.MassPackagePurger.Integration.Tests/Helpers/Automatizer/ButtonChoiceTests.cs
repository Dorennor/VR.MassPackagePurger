using VR.MassPackagePurger.Helpers.Automatizer;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Automatizer
{
    public class ButtonChoiceTests
    {
        [Test]
        public void Pick_NsisConfirmPage_PressesUninstall()
        {
            var picked = ButtonChoice.Pick<FakeButton>([new("1", "Uninstall"), new("2", "Cancel"), new("Close", "Close")]);

            Assert.That(picked?.Name, Is.EqualTo("Uninstall"));
        }

        [TestCase("Так", "Ні")]
        [TestCase("Ja", "Nein")]
        [TestCase("はい", "いいえ")]
        public void Pick_Question_PressesYes(string yes, string no)
        {
            var picked = ButtonChoice.Pick<FakeButton>([new("6", yes), new("7", no)]);

            Assert.That(picked?.Name, Is.EqualTo(yes));
        }

        [Test]
        public void Pick_NoIsTheOnlyButton_PressesNothing()
        {
            var picked = ButtonChoice.Pick<FakeButton>([new("7", "No")]);

            Assert.That(picked, Is.Null);
        }

        [Test]
        public void Pick_OnlyCancel_PressesNothing()
        {
            Assert.That(ButtonChoice.Pick<FakeButton>([new("2", "Cancel")]), Is.Null);
        }

        [Test]
        public void Pick_TurkishCancel_IsNotPressed()
        {
            var picked = ButtonChoice.Pick<FakeButton>([new("5", "İptal"), new("9", "Bilinmeyen")]);

            Assert.That(picked?.Name, Is.EqualTo("Bilinmeyen"));
        }

        [Test]
        public void Pick_UnknownButtonWhileAnotherIsDisabled_Waits()
        {
            var picked = ButtonChoice.Pick<FakeButton>([new("9", "Something"), new("2", "Cancel"), new("3", "< Back", false)]);

            Assert.That(picked, Is.Null);
        }

        [Test]
        public void Pick_DisabledForwardButton_IsNotPressed()
        {
            Assert.That(ButtonChoice.Pick<FakeButton>([new("1", "Close", false), new("2", "Cancel")]), Is.Null);
        }

        [TestCase("Au_", true)]
        [TestCase("Un", true)]
        [TestCase("Un_A", true)]
        [TestCase("Unity", false)]
        [TestCase("Vortex", false)]
        public void IsNsisCopy(string processName, bool expected)
        {
            Assert.That(WindowAutomation.IsNsisCopy(processName), Is.EqualTo(expected));
        }
    }
}
