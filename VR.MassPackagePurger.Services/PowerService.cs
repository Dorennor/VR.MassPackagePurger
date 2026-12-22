using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Native.Machine;

namespace VR.MassPackagePurger.Services
{
    public class PowerService : IPowerService
    {
        public bool Sleep()
        {
            return SystemPower.Sleep();
        }
    }
}