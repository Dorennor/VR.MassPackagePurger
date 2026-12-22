using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Automatizer
{
    internal sealed class KeyTexts : ITextProvider
    {
        public string Get(string key)
        {
            return key;
        }
    }
}
