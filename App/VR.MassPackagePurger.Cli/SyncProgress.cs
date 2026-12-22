namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// Reports on the caller's thread: the console has no UI thread to post to, and lines must stay in order.
    /// </summary>
    public sealed class SyncProgress<T> : IProgress<T>
    {
        private readonly Action<T> handler;
        private readonly Lock gate = new();

        public SyncProgress(Action<T> handler)
        {
            this.handler = handler;
        }

        public void Report(T value)
        {
            lock (this.gate)
                this.handler(value);
        }
    }
}