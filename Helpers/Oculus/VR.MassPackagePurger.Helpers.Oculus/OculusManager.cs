/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's OculusHelper OculusManager over
    IOculusEnvironment, output to a TextWriter. Manifests read with System.Text.Json instead of Newtonsoft's
    DeserializeXNode (same values); a malformed manifest is skipped and reported instead of failing the whole list; a
    match inside a folder already deleted is skipped instead of failing the removal halfway; a library listed both by
    volume id and by drive letter is listed once (the replaced drive letter differed in case).
    Removal deletes every library entry whose name contains the canonical name, as in BCU, except what belongs to another
    installed app with a longer name (BCU deleted "vendor-game-two" together with "vendor-game").
*/

using System.Text.Json;

namespace VR.MassPackagePurger.Helpers.Oculus
{
    /// <summary>
    /// Lists the apps of the Oculus libraries and removes one.
    /// </summary>
    public sealed class OculusManager
    {
        // Newtonsoft accepted both, so BCU listed such manifests.
        private static readonly JsonDocumentOptions ManifestOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

        private readonly IOculusEnvironment environment;

        private readonly TextWriter output;

        private IReadOnlyList<string>? libraryLocations;

        /// <summary>
        /// A manager over <paramref name="environment"/> that reports to <paramref name="output"/>.
        /// </summary>
        public OculusManager(IOculusEnvironment environment, TextWriter output)
        {
            ArgumentNullException.ThrowIfNull(environment);
            ArgumentNullException.ThrowIfNull(output);

            this.environment = environment;
            this.output = output;
        }

        /// <summary>
        /// The existing library folders, each once (ignoring case): trimmed, lower case, volume ids replaced by drive letters.
        /// </summary>
        public IReadOnlyList<string> LibraryLocations
        {
            get
            {
                this.libraryLocations ??= this.FindLibraryLocations();

                return this.libraryLocations;
            }
        }

        /// <summary>
        /// The installed apps: a manifest (Manifests\*.json) with a canonical name whose Software folder exists.
        /// Manifests that can't be read are skipped and passed to <paramref name="onError"/>.
        /// </summary>
        public IReadOnlyList<OculusApp> QueryApps(Action<Exception> onError)
        {
            ArgumentNullException.ThrowIfNull(onError);

            var apps = new List<OculusApp>();

            foreach (var library in this.LibraryLocations)
            {
                var software = Path.Combine(library, "Software");
                var manifests = Path.Combine(library, "Manifests");

                if (!Directory.Exists(manifests))
                    continue;

                foreach (var manifest in Directory.GetFiles(manifests).Where(file => file.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        var app = ReadManifest(manifest, software);

                        if (app is not null)
                            apps.Add(app);
                    }
                    catch (Exception exception) when (exception is SystemException or JsonException)
                    {
                        onError(exception);
                    }
                }
            }

            return apps;
        }

        /// <summary>
        /// Removes every app named <paramref name="canonicalName"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">No such app.</exception>
        public void RemoveApp(string canonicalName, Action<Exception> onError)
        {
            ArgumentNullException.ThrowIfNull(canonicalName);

            this.output.WriteLine("Looking for apps with canonical name: " + canonicalName);

            var installed = this.QueryApps(onError);
            var apps = installed
                .Where(app => canonicalName.Equals(app.CanonicalName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (apps.Count == 0)
            {
                this.output.WriteLine("Invalid app name or app can't be uninstalled");

                throw new InvalidOperationException($"{canonicalName} is not a recognized or allowed app name");
            }

            // Apps whose names contain this one: their files match too, but must stay.
            var otherNames = installed.Select(app => app.CanonicalName)
                .Where(name => name.Length > canonicalName.Length && name.Contains(canonicalName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var app in apps)
                this.RemoveApp(app, otherNames);
        }

        private static OculusApp? ReadManifest(string manifestPath, string softwareFolder)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(manifestPath), ManifestOptions);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                return null;

            var name = GetText(root, "canonicalName");

            if (string.IsNullOrWhiteSpace(name))
                return null;

            var installLocation = Path.Combine(softwareFolder, name);

            if (!Directory.Exists(installLocation))
                return null;

            var launchFile = GetText(root, "launchFile");
            string? executable = null;

            if (!string.IsNullOrWhiteSpace(launchFile))
                executable = Path.Combine(installLocation, launchFile);

            var isCore = "true".Equals(GetText(root, "isCore"), StringComparison.OrdinalIgnoreCase);

            return new OculusApp(name, GetText(root, "version"), isCore, installLocation, executable);
        }

        /// <summary>
        /// A top-level value as text, the way Newtonsoft's DeserializeXNode gave it: strings as is, true / false, numbers
        /// as written; null when missing or null.
        /// </summary>
        private static string? GetText(JsonElement root, string propertyName)
        {
            if (!root.TryGetProperty(propertyName, out var value))
                return null;

            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    return value.GetString();

                case JsonValueKind.True:
                    return "true";

                case JsonValueKind.False:
                    return "false";

                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return null;

                default:
                    return value.GetRawText();
            }
        }

        private List<string> FindLibraryLocations()
        {
            var volumes = this.environment.GetVolumeDriveLetters();

            return [.. this.environment.FindLibraryPaths()
                .Select(path => ResolveVolumes(path.Trim().ToLowerInvariant(), volumes))
                .Where(Directory.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static string ResolveVolumes(string path, IReadOnlyDictionary<string, string> volumes)
        {
            foreach (var volume in volumes)
                path = path.Replace(volume.Key, volume.Value, StringComparison.OrdinalIgnoreCase);

            return path;
        }

        private void RemoveApp(OculusApp app, IReadOnlyList<string> otherNames)
        {
            this.environment.CloseClient();
            this.output.WriteLine("Removing Oculus app: " + app.CanonicalName);

            foreach (var library in this.LibraryLocations)
            {
                bool IsOwn(string path)
                {
                    var relativePath = Path.GetRelativePath(library, path);

                    return !otherNames.Any(name => relativePath.Contains(name, StringComparison.OrdinalIgnoreCase));
                }

                // Collect the paths first so a failure doesn't stop halfway through the listing.
                var directories = Directory.GetDirectories(library, $"*{app.CanonicalName}*", SearchOption.AllDirectories).Where(IsOwn).ToList();
                var files = Directory.GetFiles(library, $"*{app.CanonicalName}*", SearchOption.AllDirectories).Where(IsOwn).ToList();

                foreach (var path in directories)
                {
                    // A folder inside one already deleted is gone with it.
                    if (!Directory.Exists(path))
                        continue;

                    this.output.WriteLine("Deleting " + path);
                    Directory.Delete(path, true);
                }

                foreach (var path in files)
                {
                    if (!File.Exists(path))
                        continue;

                    this.output.WriteLine("Deleting " + path);
                    File.Delete(path);
                }
            }

            this.environment.RestartService();
            this.output.WriteLine("Finished");
        }
    }
}
