namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// How far a turn of the mouse wheel moves the list. Up to the speed of a finger every notch counts the same; a wheel
    /// that spins freely moves the list faster the faster it spins.
    /// </summary>
    public sealed class WheelSpeed
    {
        public const int Notch = 120;

        private const int WindowMilliseconds = 200;
        private const double FingerSpeed = 25;
        private const double MaxFactor = 4;

        private readonly Queue<(int Time, double Notches)> recent = new();

        /// <param name="delta">As Windows gives it: 120 per notch, negative = down. A fast wheel puts several notches in one message.</param>
        /// <param name="time">Milliseconds; only differences count, so it may wrap around.</param>
        /// <returns>Notches to scroll, positive = down.</returns>
        public double GetNotches(int delta, int time)
        {
            var notches = -(double)delta / Notch;

            while (this.recent.TryPeek(out var oldest) && (unchecked(time - oldest.Time) > WindowMilliseconds || oldest.Notches * notches < 0))
                this.recent.Dequeue();

            this.recent.Enqueue((time, notches));
            var speed = Math.Abs(this.recent.Sum(turn => turn.Notches)) * 1000 / WindowMilliseconds;

            return notches * Math.Clamp(speed / FingerSpeed, 1, MaxFactor);
        }
    }
}
