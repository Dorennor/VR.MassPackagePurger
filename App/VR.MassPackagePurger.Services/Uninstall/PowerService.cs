using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Native.Machine;

namespace VR.MassPackagePurger.Services.Uninstall
{
    public class PowerService : IPowerService
    {
        public bool Sleep()
        {
            return SystemPower.Sleep();
        }
    }
}