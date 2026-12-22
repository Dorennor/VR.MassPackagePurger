using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    internal sealed class FakeProcessOutput : IProcessOutput
    {
        public Dictionary<string, string> Outputs { get; } = [];

        public List<string> Started { get; } = [];

        public string Read(string fileName, string arguments)
        {
            this.Started.Add($"{fileName}|{arguments}");

            return this.Outputs[arguments];
        }
    }
}
