using System.Runtime.InteropServices;

using VR.MassPackagePurger.Common.Helpers;
using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Helpers.WindowsUpdate.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return HelperProgram.Run(args, command =>
            {
                try
                {
                    new WindowsUpdateManager(new WindowsUpdateAgent(), Console.Out).Uninstall(command.Id);
                }
                catch (COMException ex)
                {
                    Console.WriteLine(WindowsUpdateErrors.Describe(ex.ErrorCode));

                    throw;
                }
            });
        }
    }
}
