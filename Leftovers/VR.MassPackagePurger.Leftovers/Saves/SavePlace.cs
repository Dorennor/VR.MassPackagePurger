namespace VR.MassPackagePurger.Leftovers.Saves
{
    internal sealed class SavePlace
    {
        public SavePlace(string path)
        {
            this.Path = path;
        }

        /// <summary>
        /// With placeholders such as "&lt;winAppData&gt;", "/" between folders and "*" for any name.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Saves, not just settings.
        /// </summary>
        public bool HoldsSaves { get; set; }

        /// <summary>
        /// Systems the place is for; empty for all.
        /// </summary>
        public List<string> Systems { get; } = [];

        public bool IsForWindows => this.Systems.Count == 0 || this.Systems.Contains("windows");
    }
}
