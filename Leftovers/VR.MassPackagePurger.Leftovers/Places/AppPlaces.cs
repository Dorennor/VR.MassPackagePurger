using System.Security;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Places
{
    internal sealed class AppPlaces : IAppPlaces
    {
        private readonly DataRoots roots;
        private readonly ILogger<AppPlaces> logger;

        public AppPlaces(DataRoots roots, ILogger<AppPlaces> logger)
        {
            this.roots = roots;
            this.logger = logger;
        }

        public IReadOnlyList<AppPlace> Read(LeftoverApp app)
        {
            return Distinct(
            [
                .. this.ReadData(app),
                .. this.TryRead(app, () => InstallerReader.Read(app)),
                .. this.TryRead(app, () => ProgramReader.Read(app, this.roots)),
            ]);
        }

        public IReadOnlyList<AppPlace> ReadData(LeftoverApp app)
        {
            if (FolderPath.Normalize(app.InstallLocation) is not { } folder || !Directory.Exists(folder))
                return [];

            return Distinct(
            [
                .. this.TryRead(app, () => GameEngineReader.Read(folder, this.roots)),
                .. this.TryRead(app, () => ElectronReader.Read(folder, this.roots)),
            ]);
        }

        private static IReadOnlyList<AppPlace> Distinct(IEnumerable<AppPlace> places)
        {
            return [.. places.Where(place => place.IsKey || !SystemFolders.HoldsKnownFolder(place.Path)).DistinctBy(place => place.Path, StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>
        /// Files of other programs may be damaged or locked; the search then goes by names, as for any app that says nothing.
        /// </summary>
        private IReadOnlyList<AppPlace> TryRead(LeftoverApp app, Func<IEnumerable<AppPlace>> read)
        {
            try
            {
                return [.. read()];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or JsonException or ArgumentException or InvalidOperationException)
            {
                this.logger.LogDebug("The files of {App} say nothing: {Reason}", app.Name, ex.Message);

                return [];
            }
        }
    }
}
