using VR.MassPackagePurger.Helpers.Automatizer;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Automatizer
{
    internal sealed record FakeButton(string Id, string Name, bool IsEnabled = true) : IButtonInfo;
}
