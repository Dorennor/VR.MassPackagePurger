
using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Leftovers.Orphans
{
    /// <summary>
    /// What a folder holds, counted up to a limit so a huge cache folder does not stall the search.
    /// </summary>
    internal sealed record FolderContent(int FileCount, bool HasExecutables, bool HasSubdirectories, bool HasFilesDirectly, DateTime LastWrite)
    {
        public static FolderContent Read(DirectoryInfo folder, int limit)
        {
            var count = 0;
            var executables = false;
            var subdirectories = false;
            var filesDirectly = false;
            var lastWrite = folder.LastWriteTime;
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };

            try
            {
                subdirectories = folder.EnumerateDirectories().Any();
                filesDirectly = folder.EnumerateFiles().Any();

                foreach (var file in folder.EnumerateFiles("*", options))
                {
                    count++;
                    executables |= ProgramFileTypes.Contains(file.Extension);

                    if (file.LastWriteTime > lastWrite)
                        lastWrite = file.LastWriteTime;

                    if (count >= limit)
                        break;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                // Unreadable: count it as holding files, so it is never "empty, safe to remove".
                count = Math.Max(count, 1);
                filesDirectly = true;
            }

            return new(count, executables, subdirectories, filesDirectly, lastWrite);
        }
    }
}