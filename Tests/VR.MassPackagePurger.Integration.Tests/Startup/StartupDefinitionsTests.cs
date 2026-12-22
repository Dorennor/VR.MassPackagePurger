using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class StartupDefinitionsTests
    {
        [Test]
        public void EachWindowOpensOnce()
        {
            var runner = new FakeProcessRunner();
            new StartupDefinitions(runner).Open([New(StartupKind.Service), New(StartupKind.ScheduledTask), New(StartupKind.Service)]);

            Assert.That(runner.Started.Select(start => start.FileName), Is.EqualTo((string[])["taskschd.msc", "services.msc"]));
        }

        private static FakeStartupEntry New(StartupKind kind)
        {
            return new(null, null, kind);
        }
    }
}
