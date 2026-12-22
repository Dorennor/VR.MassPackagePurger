using Windows.Win32;
using Windows.Win32.System.Power;

namespace VR.MassPackagePurger.Native.Machine
{
    /// <summary>
    /// Keeps the computer from falling asleep until disposed. The request is tied to the thread that made it, so it is made
    /// and cleared on a dedicated thread.
    /// </summary>
    public sealed class KeepAwakeScope : IDisposable
    {
        private readonly ManualResetEventSlim release = new();

        public KeepAwakeScope()
        {
            var thread = new Thread(this.Hold)
            {
                IsBackground = true,
                Name = "Keep awake",
            };
            thread.Start();
        }

        public void Dispose()
        {
            this.release.Set();
        }

        private void Hold()
        {
            PInvoke.SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS | EXECUTION_STATE.ES_SYSTEM_REQUIRED);
            this.release.Wait();
            PInvoke.SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);
        }
    }
}
