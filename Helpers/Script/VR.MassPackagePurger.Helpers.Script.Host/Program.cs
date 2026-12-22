using VR.MassPackagePurger.Common.Helpers;
using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Helpers.Script.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return HelperProgram.Run(args, command => new TweakManager(new TweakRegistry(), Console.Out, BuiltInTweaks.Create()).Uninstall(command.Id));
        }
    }
}
