namespace VR.MassPackagePurger.Leftovers.Saves
{
    /// <summary>
    /// A game of the save list with the places it writes to, as the list spells them.
    /// </summary>
    internal sealed class SaveGame
    {
        public SaveGame(string name)
        {
            this.Name = name;
        }

        public string Name { get; }

        public string? SteamId { get; set; }

        public List<SavePlace> Places { get; } = [];
    }
}
