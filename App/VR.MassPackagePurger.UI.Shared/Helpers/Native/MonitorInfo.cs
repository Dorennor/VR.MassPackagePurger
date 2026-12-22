using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.UI.Shared.Helpers.Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }
}