using Windows.Win32;

namespace VR.MassPackagePurger.Native.Machine
{
    public static class SystemPower
    {
        /// <summary>
        /// Sleep, or hibernation where sleep is not available. Wake-up timers stay off, as in BCU.
        /// </summary>
        public static bool Sleep()
        {
            return PInvoke.SetSuspendState(false, true, true) || PInvoke.SetSuspendState(true, true, true);
        }
    }
}
