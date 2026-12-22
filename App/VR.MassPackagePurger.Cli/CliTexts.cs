using System.Globalization;
using System.Resources;

using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// Core's texts in English, from the main app's resources.
    /// </summary>
    public sealed class CliTexts : ITextProvider
    {
        private static readonly ResourceManager Resources = new("VR.MassPackagePurger.Cli.Strings", typeof(CliTexts).Assembly);

        public string Get(string key)
        {
            return Resources.GetString(key, CultureInfo.InvariantCulture) ?? key;
        }
    }
}