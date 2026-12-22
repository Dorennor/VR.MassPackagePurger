using System.Text.Json;
using System.Text.Json.Serialization;

using VR.MassPackagePurger.Interfaces.Settings;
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

                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(this.paths.SettingsFilePath), Options);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }
    }
}