using VR.MassPackagePurger.Common.Helpers;
using VR.MassPackagePurger.Helpers.Oculus;

namespace VR.MassPackagePurger.Helpers.Oculus.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return HelperProgram.Run(args, command =>
            {
                try
                {
                    new OculusManager(new OculusEnvironment(Console.Out), Console.Out).RemoveApp(command.Id, HelperProgram.Log);
                }
                catch (InvalidOperationException ex)
                {
                    // There is no such app: nothing left to remove.
                    HelperProgram.Log(ex);
                }
            });
        }
    }
}
