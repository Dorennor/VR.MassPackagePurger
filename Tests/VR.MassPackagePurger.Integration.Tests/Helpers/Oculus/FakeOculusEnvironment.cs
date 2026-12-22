using VR.MassPackagePurger.Helpers.Oculus;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Oculus
{
    /// <summary>
    /// Oculus environment for tests: given library paths and volumes; counts client closes and service restarts instead
    /// of touching a real Oculus.
    /// </summary>
    internal sealed class FakeOculusEnvironment : IOculusEnvironment
    {
        public List<string> LibraryPaths { get; } = [];

        public Dictionary<string, string> Volumes { get; } = [];

        public int ClientCloses { get; private set; }

        public int ServiceRestarts { get; private set; }

        public IReadOnlyList<string> FindLibraryPaths()
        {
            return this.LibraryPaths;
        }

        public IReadOnlyDictionary<string, string> GetVolumeDriveLetters()
        {
            return this.Volumes;
        }

        public void CloseClient()
        {
            this.ClientCloses++;
        }

        public void RestartService()
        {
            this.ServiceRestarts++;
        }
    }
}