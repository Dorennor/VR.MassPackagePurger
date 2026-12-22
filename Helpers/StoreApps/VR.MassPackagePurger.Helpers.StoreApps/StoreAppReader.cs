/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's StoreAppHelper AppManager.QueryApps and its
    manifest / name / logo helpers over IPackageCatalog and IResourceStrings, same rules (a package whose manifest has
    no logo or no Properties is still skipped, as in BCU).
*/

using System.Xml;

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// Builds the Store app list: each package's AppxManifest.xml gives the names and logo, resources.pri resolves
    /// ms-resource names.
    /// </summary>
    public sealed class StoreAppReader
    {
        private const string ResourcePrefix = "ms-resource:";

        private static readonly int[] LogoScales = [100, 125, 150, 200, 400];

        private readonly IPackageCatalog catalog;

        private readonly IResourceStrings resources;

        /// <summary>
        /// A reader over <paramref name="catalog"/> and <paramref name="resources"/>.
        /// </summary>
        public StoreAppReader(IPackageCatalog catalog, IResourceStrings resources)
        {
            ArgumentNullException.ThrowIfNull(catalog);
            ArgumentNullException.ThrowIfNull(resources);

            this.catalog = catalog;
            this.resources = resources;
        }

        /// <summary>
        /// The apps; packages that can't be read are skipped and passed to <paramref name="onError"/>.
        /// </summary>
        public IReadOnlyList<StoreApp> ReadApps(Action<Exception> onError)
        {
            ArgumentNullException.ThrowIfNull(onError);

            var apps = new List<StoreApp>();

            foreach (var package in this.catalog.FindPackages(onError))
            {
                var app = this.TryRead(package, onError);

                if (app is not null)
                    apps.Add(app);
            }

            return apps;
        }

        private static string? ReadManifest(StorePackage package, Action<Exception> onError)
        {
            try
            {
                var file = Path.Combine(package.InstalledPath, "AppxManifest.xml");

                if (!File.Exists(file))
                    return null;

                var contents = File.ReadAllText(file);

                if (string.IsNullOrWhiteSpace(contents))
                    return null;

                return contents;
            }
            catch (SystemException exception)
            {
                onError(exception);

                return null;
            }
        }

        private static string? FirstValidName(params string?[] names)
        {
            return names.FirstOrDefault(name => !string.IsNullOrEmpty(name) && !name.StartsWith(ResourcePrefix, StringComparison.Ordinal));
        }

        /// <summary>
        /// The logo file: the manifest path, else one of its scaled variants, in the package or in its en-us folder. A missing
        /// logo path throws (BCU skipped such packages).
        /// </summary>
        private static string? FindLogo(string appDirectory, string? logoPath)
        {
            var logo = Path.Combine(appDirectory, logoPath!);

            if (File.Exists(logo))
                return logo;

            string[] places = [logo, Path.Combine(appDirectory, "en-us", logoPath!)];

            return places.SelectMany(place => LogoScales.Select(scale => Path.ChangeExtension(place, $"scale-{scale}.png"))).FirstOrDefault(File.Exists);
        }

        private StoreApp? TryRead(StorePackage package, Action<Exception> onError)
        {
            var manifest = ReadManifest(package, onError);

            if (manifest is null)
                return null;

            try
            {
                string? externalPath = null;

                if (!package.EffectivePath.Equals(package.InstalledPath, StringComparison.OrdinalIgnoreCase))
                    externalPath = package.EffectivePath;

                var document = new XmlDocument();
                document.LoadXml(manifest);

                // Namespaces are mandatory in XPath, even for the default one.
                var namespaces = new XmlNamespaceManager(document.NameTable);
                namespaces.AddNamespace("ns", document.DocumentElement!.NamespaceURI);
                var properties = document.DocumentElement.SelectSingleNode("//ns:Properties", namespaces)!;

                var displayNameValue = properties.SelectSingleNode("ns:DisplayName/text()", namespaces)?.Value;
                var logoValue = properties.SelectSingleNode("ns:Logo/text()", namespaces)?.Value;
                var publisherValue = properties.SelectSingleNode("ns:PublisherDisplayName/text()", namespaces)?.Value;

                var displayName = this.ResolveName(package.InstalledPath, package.Name, displayNameValue);
                var logo = FindLogo(package.InstalledPath, logoValue);
                var publisher = this.ResolveName(package.InstalledPath, package.Name, publisherValue);

                if (externalPath is not null)
                {
                    displayName ??= this.ResolveName(externalPath, package.Name, displayNameValue);
                    logo ??= FindLogo(externalPath, logoValue);

                    // Visual Studio Code registers a subfolder of the app, its logo path starts at the folder above
                    if (logo is null && Path.GetDirectoryName(externalPath) is { } parent)
                        logo = FindLogo(parent, logoValue);

                    publisher ??= this.ResolveName(externalPath, package.Name, publisherValue);
                }

                return new StoreApp(
                    package.FullName,
                    FirstValidName(displayName, displayNameValue, package.DisplayName) ?? package.InstalledLocationName,
                    FirstValidName(publisher, package.PublisherDisplayName) ?? string.Empty,
                    logo,
                    package.InstalledPath,
                    package.IsSystemSigned);
            }
            catch (SystemException exception)
            {
                onError(exception);

                return null;
            }
        }

        /// <summary>
        /// A plain name as is; an ms-resource:... name looked up in resources.pri (three key forms, as BCU did), or null.
        /// </summary>
        private string? ResolveName(string appDirectory, string packageName, string? name)
        {
            if (!Uri.TryCreate(name, UriKind.Absolute, out var uri))
                return name;

            var priPath = Path.Combine(appDirectory, "resources.pri");
            string[] keys =
            [
                $"ms-resource://{packageName}/resources/{uri.Segments.Last()}",
                $"ms-resource://{packageName}/{string.Concat(uri.Segments.Skip(1))}",
                name!,
            ];

            foreach (var key in keys)
            {
                var value = this.resources.Load(priPath, key).Trim();

                if (!string.IsNullOrEmpty(value))
                    return value;
            }

            return null;
        }
    }
}