using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.Settings;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Services.Settings
{
    public class JsonSettingsStore : ISettingsStore
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() },
        };

        private readonly AppPaths paths;
        private bool isFileUnread;

        public JsonSettingsStore(AppPaths paths)
        {
            this.paths = paths;
        }

        public AppSettings Load()
        {
            var settings = this.Read() ?? new AppSettings();
            settings.Normalize();

            return settings;
        }

        public void Save(AppSettings settings)
        {
            try
            {
                var temp = this.paths.SettingsFilePath + ".tmp";
                Directory.CreateDirectory(this.paths.BaseDirectory);

                if (this.isFileUnread)
                    this.KeepOldFile();

                File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
                File.Move(temp, this.paths.SettingsFilePath, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Read-only folder: the app still works, it only forgets the layout.
            }
        }

        private AppSettings? Read()
        {
            try
            {
                if (!File.Exists(this.paths.SettingsFilePath))
                    return null;

                var settings = SettingsReader.Read(File.ReadAllText(this.paths.SettingsFilePath), Options, out var skipped);

                if (settings is null || skipped.Count > 0)
                {
                    AppLog.For(typeof(JsonSettingsStore)).LogWarning("Settings.json could not be read completely (nothing: {IsLost}), defaults are used for: {Values}. Copy: {Copy}",
                        settings is null, string.Join(", ", skipped), this.paths.OldSettingsFilePath);
                    this.KeepOldFile();
                }

                return settings;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // In use, for example: the next save must not be the end of it
                this.isFileUnread = true;

                return null;
            }
        }

        private void KeepOldFile()
        {
            if (File.Exists(this.paths.SettingsFilePath))
                File.Copy(this.paths.SettingsFilePath, this.paths.OldSettingsFilePath, true);

            this.isFileUnread = false;
        }
    }
}