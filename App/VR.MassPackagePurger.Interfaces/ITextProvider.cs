namespace VR.MassPackagePurger.Interfaces
{
    /// <summary>
    /// Localized texts for what Core produces itself (leftover reasons, categories); the UI owns the resources.
    /// </summary>
    public interface ITextProvider
    {
        string Get(string key);
    }
}