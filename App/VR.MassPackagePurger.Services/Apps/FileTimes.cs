using VR.MassPackagePurger.Interfaces.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    public class FileTimes : IFileTimes
    {
        public DateTime? GetFileCreationTime(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                if (File.Exists(path))
                    return File.GetCreationTime(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }

            return null;
        }

        public DateTime? GetDirectoryLastWriteTime(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                if (Directory.Exists(path))
                    return Directory.GetLastWriteTime(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }

            return null;
        }

        public DateTime? GetDirectoryCreationTime(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            try
            {
                if (Directory.Exists(path))
                    return Directory.GetCreationTime(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return null;
            }

            return null;
        }
    }
}