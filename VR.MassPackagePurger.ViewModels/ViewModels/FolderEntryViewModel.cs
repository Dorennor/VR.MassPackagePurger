using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// A row of the folder removal tree. A ticked folder goes with everything in it, so unticking anything unticks the
    /// folders above it, and (un)ticking a folder does the same to its content.
    /// </summary>
    public partial class FolderEntryViewModel : ObservableObject
    {
        private readonly FolderEntry entry;
        private readonly FolderEntryViewModel? parent;
        private readonly Action selectionChanged;
        private IReadOnlyList<FolderEntryViewModel>? children;

        [ObservableProperty]
        private bool isExpanded;

        private bool isChecked = true;

        public FolderEntryViewModel(FolderEntry entry, FolderEntryViewModel? parent, Action selectionChanged)
        {
            this.entry = entry;
            this.parent = parent;
            this.selectionChanged = selectionChanged;
        }

        public string Name => this.entry.Name;

        public string Path => this.entry.Path;

        public bool IsFolder => this.entry.IsFolder;

        public bool IsLink => this.entry.IsLink;

        public string SizeText => SizeFormatter.Format(this.entry.Size);

        /// <summary>
        /// Rows are made when the tree first asks for them: an app folder can hold tens of thousands of files.
        /// </summary>
        public IReadOnlyList<FolderEntryViewModel> Children
        {
            get
            {
                this.children ??= [.. this.entry.Children.Select(child => new FolderEntryViewModel(child, this, this.selectionChanged) { isChecked = this.isChecked })];

                return this.children;
            }
        }

        public bool IsChecked
        {
            get
            {
                return this.isChecked;
            }

            set
            {
                if (this.isChecked == value)
                    return;

                this.SetWithContent(value);

                if (!value)
                    this.parent?.UncheckUpwards();

                this.selectionChanged();
            }
        }

        /// <summary>
        /// The ticked files and folders; a ticked folder stands for its whole content.
        /// </summary>
        public IEnumerable<FolderEntry> GetSelected()
        {
            if (this.isChecked)
                return [this.entry];

            // Content nobody has seen yet was never ticked apart from its folder.
            if (this.children is null)
                return [];

            return this.children.SelectMany(child => child.GetSelected());
        }

        private void SetWithContent(bool value)
        {
            this.isChecked = value;
            this.OnPropertyChanged(nameof(this.IsChecked));

            if (this.children is null)
                return;

            foreach (var child in this.children)
                child.SetWithContent(value);
        }

        private void UncheckUpwards()
        {
            // The siblings stay ticked, so they need rows of their own before this folder stops standing for them.
            _ = this.Children;
            this.isChecked = false;
            this.OnPropertyChanged(nameof(this.IsChecked));
            this.parent?.UncheckUpwards();
        }
    }
}
