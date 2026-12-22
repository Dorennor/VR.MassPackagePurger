using System.Text.Encodings.Web;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.History;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.History;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Services.History
{
    /// <summary>
    /// History.json next to the exe. The history is a convenience: a file that can't be read or written never stops an uninstall.
    /// </summary>
    public class JsonHistoryStore : IHistoryStore
    {
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private readonly string path;

        public JsonHistoryStore(AppPaths paths)
        {
            this.path = paths.HistoryFilePath;
        }

        public IReadOnlyList<HistoryEntry> Load()
        {
            try
            {
                return [.. this.Read().OrderByDescending(entry => entry.Date)];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.For(typeof(JsonHistoryStore)).LogWarning("The history can't be read: {Reason}", ex.Message);

                return [];
            }
        }

        public void Add(HistoryEntry entry)
        {
            this.Write(() => [.. this.Read(), entry]);
        }

        public void Clear()
        {
            this.Write(() => []);
        }

        private void Write(Func<IReadOnlyList<HistoryEntry>> getEntries)
        {
            try
            {
                var temp = this.path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(getEntries(), Options));
                File.Move(temp, this.path, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.For(typeof(JsonHistoryStore)).LogWarning("The history can't be saved: {Reason}", ex.Message);
            }
        }

        private IReadOnlyList<HistoryEntry> Read()
        {
            if (!File.Exists(this.path))
                return [];

            try
            {
                return JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(this.path), Options) ?? [];
            }
            catch (JsonException ex)
            {
                AppLog.For(typeof(JsonHistoryStore)).LogWarning("The history is damaged, a copy is kept as {Copy}: {Reason}", this.path + ".old", ex.Message);
                File.Copy(this.path, this.path + ".old", true);

                return [];
            }
        }
    }
}