namespace VR.MassPackagePurger.Services.Filtering
{
    /// <summary>
    /// Log scale for the size range slider: position 0 = no lower bound, <see cref="MaxPosition"/> = no upper bound,
    /// every 10 steps in between double the size, from 1 MB up to 1 TB. Small apps and 200 GB games both get room.
    /// </summary>
    public static class SizeScale
    {
        public const double MaxPosition = 200;

        private const double StepsPerDoubling = 10;
        private const double Mb = 1024 * 1024;

        public static long? ToMinBytes(double position)
        {
            if (position <= 0)
                return null;

            return ToBytes(position);
        }

        public static long? ToMaxBytes(double position)
        {
            if (position >= MaxPosition)
                return null;

            return ToBytes(position);
        }

        public static double ToPosition(long? bytes, double whenNull)
        {
            if (bytes is not { } value)
                return whenNull;

            if (value <= Mb)
                return 0;

            var position = Math.Log2(value / Mb) * StepsPerDoubling;

            return Math.Clamp(Math.Round(position), 0, MaxPosition);
        }

        private static long ToBytes(double position)
        {
            return (long)(Mb * Math.Pow(2, Math.Round(position) / StepsPerDoubling));
        }
    }
}