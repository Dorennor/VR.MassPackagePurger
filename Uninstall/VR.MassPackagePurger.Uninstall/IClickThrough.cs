namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Presses the buttons in the windows of uninstallers that are not as quiet as they should be.
    /// </summary>
    public interface IClickThrough
    {
        /// <summary>
        /// Does nothing when it is not available.
        /// </summary>
        void Start();

        void Watch(IEnumerable<int> processIds);

        void Stop();
    }
}
