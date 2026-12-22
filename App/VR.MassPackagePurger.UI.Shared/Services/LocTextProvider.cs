using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.UI.Shared.Services
{
    public class LocTextProvider : ITextProvider
    {
        public string Get(string key)
        {
            return Loc.Get(key);
        }
    }
}