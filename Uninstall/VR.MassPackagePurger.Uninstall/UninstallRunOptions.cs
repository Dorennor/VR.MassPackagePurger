namespace VR.MassPackagePurger.Uninstall
{
    public sealed class UninstallRunOptions
    {
        /// <summary>
        /// Nothing is started; every app counts as removed after a moment.
        /// </summary>
        public bool Simulate { get; init; }

        /// <summary>
        /// Quiet uninstallers that do nothing for a while are ended.
        /// </summary>
        public bool EndStuck { get; init; }

        /// <summary>
        /// A quiet uninstaller that failed gets a second try.
        /// </summary>
        public bool RetryFailed { get; init; }

        /// <summary>
        /// Windows that a quiet uninstaller shows anyway are clicked through.
        /// </summary>
        public bool ClickThrough { get; init; }

        /// <summary>
        /// Never two uninstallers with their own windows at the same time.
        /// </summary>
        public bool OneLoudAtATime { get; init; } = true;

        public int MaxAtOnce { get; init; } = 1;
    }
}
