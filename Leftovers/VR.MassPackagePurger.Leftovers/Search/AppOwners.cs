using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Whose a folder or key is, going by the names on the way to it: "Mozilla\Firefox\Installer" is Firefox's.
    /// </summary>
    internal sealed class AppOwners
    {
        /// <summary>
        /// Shorter names say who the owner is only below a folder of the publisher.
        /// </summary>
        private const int MinimumLength = 5;

        private const int MinimumWordLength = 4;

        private readonly ILookup<string, LeftoverApp> byName;
        private readonly ILookup<string, LeftoverApp> byPublisher;
        private readonly ILookup<string, LeftoverApp> byWord;
        private readonly ILookup<string, LeftoverApp> byProgram;

        private readonly InstallFolderNames folderNames;

        public AppOwners(IReadOnlyList<LeftoverApp> installed, InstallFolderNames folderNames)
        {
            this.folderNames = folderNames;
            this.byName = installed.SelectMany(this.GetNames).ToLookup(pair => pair.Key, pair => pair.Value);
            this.byPublisher = installed.ToLookup(app => NameKey.Create(app.Publisher));
            this.byProgram = installed.SelectMany(app => app.ProgramNames.Select(name => KeyValuePair.Create(name, app))).ToLookup(pair => pair.Key, pair => pair.Value);
            this.byWord = installed.SelectMany(app => NameKey.GetWords(app.ProductName).Select(word => KeyValuePair.Create(word, app)))
                .ToLookup(pair => pair.Key, pair => pair.Value);
        }

        /// <summary>
        /// Lowers the item when an installed app has a better claim to it, and weighs the words of a loose match.
        /// </summary>
        /// <param name="names">Names from below the place searched down to the item itself.</param>
        public void Rate(LeftoverApp app, Leftover leftover, IReadOnlyList<string> names)
        {
            if (!this.RateOwner(app, leftover, names))
                this.WeighWords(app, leftover, names[^1]);
        }

        /// <returns>True when the item has the app's own name.</returns>
        public bool RateOwner(LeftoverApp app, Leftover leftover, IReadOnlyList<string> names)
        {
            var product = NameKey.Create(app.FullName);
            var others = this.Find(names).Where(other => !IsSame(app, other)).ToList();
            var isInPublisherFolder = names.SkipLast(1).Any(name => NameKey.AreEqual(app.Publisher, name));

            // "Launcher" is what is left of "Epic Games Launcher" by Epic Games, but in "Rockstar Games" it is another one
            var isLeftOfName = !isInPublisherFolder && NameKey.WithoutPublisher(app) == NameKey.Create(names[^1]) && !NameKey.AreEqual(app.ProductName, names[^1]);
            var isOwnName = NameMatcher.IsNameOf(app, names[^1]) || NameKey.AreEqual(app.ProductName, names[^1])
                || NameKey.AreEqual(this.folderNames.Find(app), names[^1]);

            if (others.Find(other => NameKey.Create(other.FullName) == product) is { } version)
                leftover.Score.Add(Scores.SharedWithOther with { Detail = version.Name });
            else if (others.Count > 0 && (!isOwnName || isLeftOfName || !NameKey.AreEqual(app.FullName, names[^1]) && NameKey.AreEqual(others[0].FullName, names[^1])))
                leftover.Score.Add(Scores.BelongsToOther with { Detail = others[0].Name });

            if (NameMatcher.IsPublisherName(app, names[^1]) && this.FindOfPublisher(app) is { } sibling)
                leftover.Score.Add(Scores.PublisherStillUsed with { Detail = sibling.Name });

            return isOwnName;
        }

        /// <summary>
        /// The installed app a data folder belongs to by the names on the way to it. Store apps are left out: Windows keeps their data apart.
        /// </summary>
        public LeftoverApp? FindOwner(IReadOnlyList<string> names)
        {
            return this.Find(names).FirstOrDefault(app => app.Installer != InstallerKind.StoreApp);
        }

        /// <summary>
        /// Another installed app that has a program of this name.
        /// </summary>
        /// <param name="app">The one that is removed, null when the folder belongs to no known app.</param>
        public LeftoverApp? FindByProgram(string name, LeftoverApp? app)
        {
            return this.byProgram[NameKey.Create(name)].FirstOrDefault(other => app is null || !IsSame(app, other));
        }

        /// <summary>
        /// Other installed apps with the same product name: versions next to each other.
        /// </summary>
        public IReadOnlyList<LeftoverApp> GetOtherVersions(LeftoverApp app)
        {
            return [.. this.byName[NameKey.Create(app.FullName)].Where(other => !IsSame(app, other)).Distinct()];
        }

        /// <summary>
        /// "Blender\4.2" when another version of Blender stays: the folder or key of the removed version alone.
        /// </summary>
        /// <param name="name">Named after a version.</param>
        public bool IsOwnVersion(LeftoverApp app, string name, IReadOnlyList<string> parentNames)
        {
            var number = name.TrimStart('v', 'V');

            if (!NumberedName.IsVersion(number, app.Version) || !parentNames.Any(parent => NameKey.AreEqual(parent, app.ProductName)))
                return false;

            var others = this.GetOtherVersions(app);

            return others.Count > 0 && !others.Any(other => NumberedName.IsVersion(number, other.Version));
        }

        private IEnumerable<LeftoverApp> Find(IReadOnlyList<string> names)
        {
            var keys = names.Select(NameKey.Create).ToList();

            // The deepest name is the closest owner
            for (var i = keys.Count - 1; i >= 0; i--)
            {
                foreach (var app in this.byName[keys[i]])
                {
                    var isFullName = keys[i].Length >= MinimumLength && keys[i] == NameKey.Create(app.FullName);

                    if (isFullName || keys.Take(i).Contains(NameKey.Create(app.Publisher)))
                        yield return app;
                }
            }
        }

        private LeftoverApp? FindOfPublisher(LeftoverApp app)
        {
            var publisher = NameKey.Create(app.Publisher);

            if (publisher.Length == 0)
                return null;

            return this.byPublisher[publisher].FirstOrDefault(other => !IsSame(app, other));
        }

        /// <summary>
        /// A word no other app has in its name says more than one that many have ("Studio", "Player").
        /// </summary>
        private void WeighWords(LeftoverApp app, Leftover leftover, string name)
        {
            var shared = NameKey.GetWords(app.ProductName).Intersect(NameKey.GetWords(name)).Where(word => word.Length >= MinimumWordLength).ToList();

            if (shared.Count == 0)
                return;

            var product = NameKey.Create(app.ProductName);

            if (shared.Any(word => this.byWord[word].All(other => NameKey.Create(other.ProductName) == product)))
                leftover.Score.Add(Scores.RareWord);
            else
                leftover.Score.Add(Scores.CommonWords);
        }

        private IEnumerable<KeyValuePair<string, LeftoverApp>> GetNames(LeftoverApp app)
        {
            var product = NameKey.Create(app.FullName);

            if (product.Length == 0)
                yield break;

            yield return new(product, app);

            // "Mozilla Firefox" by Mozilla is "Firefox" in its publisher's folder
            if (NameKey.WithoutPublisher(app) is { Length: > 0 } ownName)
                yield return new(ownName, app);

            if (this.folderNames.Find(app) is { } folder && NameKey.Create(folder) is { } folderKey && folderKey != product)
                yield return new(folderKey, app);
        }

        /// <summary>
        /// The entry names no folder of its own, but its uninstaller is in the other's.
        /// </summary>
        private static bool IsUninstalledFrom(LeftoverApp entry, LeftoverApp other)
        {
            return entry.InstallLocation is null
                && FolderPath.Normalize(other.InstallLocation) is { } folder
                && FolderPath.IsInside(folder, FolderPath.Normalize(entry.UninstallerLocation));
        }

        private static bool IsPackageOf(LeftoverApp app, LeftoverApp package)
        {
            return NameKey.AreEqual(app.ProductName, package.ProductName);
        }

        /// <summary>
        /// The same app listed twice, by another source for example.
        /// </summary>
        public static bool IsSame(LeftoverApp app, LeftoverApp other)
        {
            if (ReferenceEquals(app, other))
                return true;

            // A Store package next to the program is its Explorer extension; the data of real Store apps is kept apart by Windows
            if (other.Installer == InstallerKind.StoreApp && app.Installer != InstallerKind.StoreApp && IsPackageOf(app, other))
                return true;

            var location = FolderPath.Normalize(app.InstallLocation);

            if (location is not null && location.Equals(FolderPath.Normalize(other.InstallLocation), StringComparison.OrdinalIgnoreCase))
                return true;

            // A setup program and the package it installed, "EA app" twice: only one of them says where the app is
            if (app.Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase) && (IsUninstalledFrom(app, other) || IsUninstalledFrom(other, app)))
                return true;

            return string.IsNullOrEmpty(other.RegistryPath) && !string.IsNullOrEmpty(app.RegistryPath) && app.Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase);
        }
    }
}