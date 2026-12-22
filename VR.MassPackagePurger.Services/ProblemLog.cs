using VR.MassPackagePurger.Common.Errors;
using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Services
{
    public sealed class ProblemLog : IProblemLog, IDisposable
    {
        private readonly Lock problemsLock = new();
        private readonly List<string> problems = [];

        public ProblemLog()
        {
            ErrorReports.Reported += this.OnReported;
        }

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

        public void Dispose()
        {
            ErrorReports.Reported -= this.OnReported;
        }

        private void OnReported(object? sender, ErrorReport report)
        {
            var problem = $"{report.Context}: {report.Exception.Message}";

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
