namespace VR.MassPackagePurger.Helpers.Automatizer
{
    internal interface IButtonInfo
    {
        string Id { get; }

        string Name { get; }

        bool IsEnabled { get; }
    }
}
