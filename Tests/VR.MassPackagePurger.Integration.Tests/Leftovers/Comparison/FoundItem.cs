using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Comparison
{
    /// <param name="App">Number of the removed app in its list.</param>
    /// <param name="Path">Written as in <see cref="KnownApp.Places"/>.</param>
    internal sealed record FoundItem(int App, string Path, LeftoverConfidence Confidence)
    {
        public bool IsSure => this.Confidence >= LeftoverConfidence.Good;
    }
}
