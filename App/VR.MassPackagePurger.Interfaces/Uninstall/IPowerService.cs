namespace VR.MassPackagePurger.Interfaces.Uninstall
{
    public interface IPowerService
    {
        /// <summary>
        /// BCU "Put PC to sleep when done": sleep, or hibernate when sleep is not available.
        /// </summary>
        bool Sleep();
    }
}