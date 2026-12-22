using System.Globalization;
using System.IO;

using VR.MassPackagePurger.Models.History;

namespace VR.MassPackagePurger.ViewModels.History
{
    public class HistoryEntryViewModel
    {
        private readonly HistoryEntry entry;

        public HistoryEntryViewModel(HistoryEntry entry)
        {
            this.entry = entry;
            this.HasBackup = entry.BackupDirectory.Length > 0 && Directory.Exists(entry.BackupDirectory);
        }

        public string DateText => this.entry.Date.LocalDateTime.ToString("g", CultureInfo.CurrentCulture);

        public string AppsText
        {
            get
            {
                if (this.entry.Apps.Count == 0)
                    return Loc.Get("Summary_CleanupDone");

                return string.Join(Environment.NewLine, this.entry.Apps.Select(Describe));
            }
        }

        public string Details
        {
            get
            {
                var parts = new List<string>();

                if (this.entry.AppsBytes > 0)
                    parts.Add(Loc.Format("Summary_AppsSize", SizeFormatter.Format(this.entry.AppsBytes)));

                if (this.entry.LeftoversRemoved > 0)
                    parts.Add(Loc.Format("Summary_RemovedCount", this.GetLeftoversText()));

                return string.Join(Environment.NewLine, parts.Select(part => part.TrimEnd('.', '。')));
            }
        }

        /// <summary>
        /// The user may have deleted the folder since.
        /// </summary>
        public bool HasBackup { get; }

        public string BackupDirectory => this.entry.BackupDirectory;

        private string GetLeftoversText()
        {
            var count = this.entry.LeftoversRemoved.ToString(CultureInfo.CurrentCulture);

            if (this.entry.LeftoversBytes == 0)
                return count;

            return $"{count} ({SizeFormatter.Format(this.entry.LeftoversBytes)})";
        }

        private static string Describe(HistoryApp app)
        {
            var text = app.Name;

            if (app.Version.Length > 0 && !app.Name.Contains(app.Version, StringComparison.Ordinal))
                text += " " + app.Version;

            if (!app.IsRemoved)
                text += $" ({Loc.Get("History_NotRemoved")})";

            return text;
        }
    }
}