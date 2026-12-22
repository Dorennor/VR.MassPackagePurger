using FlaUI.Core.AutomationElements;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// A button of an uninstaller window as it was when the window was read.
    /// </summary>
    internal sealed class WindowButton : IButtonInfo
    {
        public WindowButton(AutomationElement element)
        {
            this.Element = element;
            this.Id = element.Properties.AutomationId.ValueOrDefault ?? string.Empty;
            this.Name = element.Properties.Name.ValueOrDefault ?? string.Empty;
            this.IsEnabled = element.Properties.IsEnabled.ValueOrDefault;
        }

        public AutomationElement Element { get; }

        public string Id { get; }

        public string Name { get; }

        public bool IsEnabled { get; }
    }
}
