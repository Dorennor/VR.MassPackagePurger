using System.Diagnostics;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// The automation gave up; <see cref="Process"/> is the uninstaller that may still be open.
    /// </summary>
    internal sealed class AutomationException : Exception
    {
        public AutomationException(Exception reason, Process? process)
            : base(reason.Message, reason)
        {
            this.Process = process;
        }

        public Process? Process { get; }
    }
}
