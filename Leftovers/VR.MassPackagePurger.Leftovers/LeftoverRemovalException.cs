namespace VR.MassPackagePurger.Leftovers
{
    public sealed class LeftoverRemovalException : IOException
    {
        public LeftoverRemovalException(LeftoverRemovalProblem problem, string path)
            : base($"{problem}: {path}")
        {
            this.Problem = problem;
        }

        public LeftoverRemovalProblem Problem { get; }
    }
}