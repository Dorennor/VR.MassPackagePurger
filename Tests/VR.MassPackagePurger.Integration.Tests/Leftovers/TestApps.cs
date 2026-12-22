using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    internal static class TestApps
    {
        public static LeftoverApp Create(string name, string publisher = "Contoso", string? installLocation = null, params string[] programs)
        {
            return new()
            {
                Name = name,
                ProductName = name,
                Publisher = publisher,
                InstallLocation = installLocation,
                Executables = programs,
            };
        }
    }
}
