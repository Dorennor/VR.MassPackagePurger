using System.Windows.Markup;

using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.UI.Shared.Helpers
{
    /// <summary>
    /// XAML: <c>Text="{helpers:Tr Rescan}"</c> → the localized string for that key.
    /// </summary>
    [MarkupExtensionReturnType(typeof(string))]
    public class TrExtension : MarkupExtension
    {
        public TrExtension()
        {
        }

        public TrExtension(string key)
        {
            this.Key = key;
        }

        [ConstructorArgument("key")]
        public string Key { get; set; } = string.Empty;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return Loc.Get(this.Key);
        }
    }
}