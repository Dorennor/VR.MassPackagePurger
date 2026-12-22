using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Services
{
    public sealed class ProblemLog : IProblemLog
    {
        private readonly Lock problemsLock = new();
        private readonly List<string> problems = [];

        public event EventHandler? Changed;

        public IReadOnlyList<string> Problems
        {
            get
            {
                lock (this.problemsLock)
                    return [.. this.problems];
            }
        }

        public void Clear()
        {
            lock (this.problemsLock)
                this.problems.Clear();

            this.Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Called by the log (<see cref="Logging.SkippedPartProvider"/>).
        /// </summary>
        public void Add(string part, Exception exception)
        {
            var problem = $"{part}: {exception.Message}";

            lock (this.problemsLock)
            {
                if (this.problems.Contains(problem))
                    return;

                this.problems.Add(problem);
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
