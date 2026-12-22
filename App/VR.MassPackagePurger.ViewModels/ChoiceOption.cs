namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// A value with its display label, for combo boxes.
    /// </summary>
    public record ChoiceOption<T>(T Value, string Label);
}