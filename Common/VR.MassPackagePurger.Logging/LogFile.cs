using System.Security.AccessControl;
using System.Text;

namespace VR.MassPackagePurger.Logging
{
    /// <summary>
    /// One text file that several of our programs may write at the same time. A log that can't be written is no reason to fail.
    /// </summary>
    internal sealed class LogFile : IDisposable
    {
        private readonly Lock gate = new();
        private readonly string path;
        private readonly long largestSize;
        private FileStream? stream;
        private bool isClosed;

        public LogFile(string path, long largestSize)
        {
            this.path = path;
            this.largestSize = largestSize;
        }

        public void Write(string text)
        {
            lock (this.gate)
            {
                if (this.isClosed)
                    return;

                try
                {
                    this.stream ??= this.Open();
                    this.stream.Write(Encoding.UTF8.GetBytes(text));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    this.Close();
                }
            }
        }

        public void Dispose()
        {
            lock (this.gate)
                this.Close();
        }

        private void Close()
        {
            this.isClosed = true;
            this.stream?.Dispose();
            this.stream = null;
        }

        private FileStream Open()
        {
            var file = new FileInfo(this.path);
            file.Directory?.Create();

            if (file.Exists && file.Length > this.largestSize)
                this.KeepAsOld();

            // With the right to append only, Windows itself puts every write at the end, also between programs
            return new FileInfo(this.path).Create(FileMode.Append, FileSystemRights.AppendData | FileSystemRights.Synchronize,
                FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null);
        }

        private void KeepAsOld()
        {
            try
            {
                File.Move(this.path, Path.ChangeExtension(this.path, ".old.log"), true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Another program has it open: the next start tries again.
            }
        }
    }
}
