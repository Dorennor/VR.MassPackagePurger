using VR.MassPackagePurger.Models.History;

namespace VR.MassPackagePurger.Interfaces.History
{
    public interface IHistoryStore
    {
        /// <summary>
        /// The newest first.
        /// </summary>
        IReadOnlyList<HistoryEntry> Load();

        void Add(HistoryEntry entry);

        void Clear();
    }
}