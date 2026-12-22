using System.Diagnostics;

namespace VR.MassPackagePurger.Common.Errors
{
    /// <summary>
    /// Problems the scan or the leftover search survives (one app source or scanner failed). BCU's code stopped in a modal
    /// message box for each, also in the console; now it reports here, goes on, and the program decides how to show it.
    /// Static because BCU's static code is the sender; becomes an injected service when that code moves (Legacy_Plan.md).
    /// </summary>
    public static class ErrorReports
    {
        public static event EventHandler<ErrorReport>? Reported;

        public static void Report(string context, Exception exception)
        {
            Trace.WriteLine($"{context}: {exception}");
            Reported?.Invoke(null, new ErrorReport(context, exception));
        }
    }
}
