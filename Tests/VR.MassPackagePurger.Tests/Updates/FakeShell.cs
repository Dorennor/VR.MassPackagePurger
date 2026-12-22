using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.Tests.Updates
{
    internal sealed class FakeShell : IShellService
    {
        public List<string> Urls { get; } = [];

        public void OpenUrl(string url)
        {
            this.Urls.Add(url);
        }

        public void OpenFolder(string path)
        {
            throw new NotSupportedException();
        }

        public void OpenRegistryKey(string keyPath)
        {
            throw new NotSupportedException();
        }

        public void SelectInExplorer(string filePath)
        {
            throw new NotSupportedException();
        }

        public void StartFile(string path)
        {
            throw new NotSupportedException();
        }

        public void CopyText(string text)
        {
            throw new NotSupportedException();
        }
    }
}
