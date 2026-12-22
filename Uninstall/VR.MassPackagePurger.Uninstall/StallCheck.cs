/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Notices uninstallers that hang: no processor time and no reading or writing for about half a minute.
    /// </summary>
    internal sealed class StallCheck
    {
        private const double BusyProcessorShare = 0.01;
        private const double BusyBytesPerSecond = 10 * 1024;
        private const int MaxIdleRounds = 30;

        private readonly TimeProvider time;
        private readonly TimeSpan round;
        private int idleRounds;

        public StallCheck(TimeProvider time, TimeSpan round)
        {
            this.time = time;
            this.round = round;
        }

        /// <summary>
        /// Watches the processes for one round (it blocks that long). True when they have been idle for too long.
        /// </summary>
        public bool IsStuck(IReadOnlyList<IRunningProcess> processes)
        {
            var start = this.time.GetTimestamp();
            var before = processes.Select(process => process.GetUsage()).ToList();
            Thread.Sleep(this.round);
            var seconds = this.time.GetElapsedTime(start).TotalSeconds;
            var measured = 0;

            for (var index = 0; index < processes.Count; index++)
            {
                if (before[index] is not { } first || processes[index].GetUsage() is not { } second)
                    continue;

                measured++;

                if ((second.ProcessorTime - first.ProcessorTime).TotalSeconds / seconds > BusyProcessorShare
                    || (second.TransferredBytes - first.TransferredBytes) / seconds > BusyBytesPerSecond)
                {
                    this.idleRounds = 0;

                    return false;
                }
            }

            // Nothing could be measured: that says nothing.
            if (measured == 0)
                this.idleRounds = 0;
            else
                this.idleRounds++;

            return this.idleRounds > MaxIdleRounds;
        }
    }
}
