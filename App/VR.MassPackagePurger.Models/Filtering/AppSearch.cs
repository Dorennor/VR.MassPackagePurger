using System.Text.RegularExpressions;

using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// The search box with BCU's options: comparison method, target property and inverted results.
    /// Built once per change of the text or options, then matched against every app.
    /// </summary>
    public sealed class AppSearch
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

        private readonly string text;
        private readonly string[] words;
        private readonly Regex? regex;

        public AppSearch(string? text, SearchComparison comparison, SearchTarget target, bool invert)
        {
            this.text = (text ?? string.Empty).Trim();
            this.Comparison = comparison;
            this.Target = target;
            this.Invert = invert;
            this.words = this.text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (comparison == SearchComparison.Regex && this.text.Length > 0)
            {
                try
                {
                    this.regex = new Regex(this.text, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
                }
                catch (ArgumentException ex)
                {
                    this.Error = ex.Message;
                }
            }
        }

        public static AppSearch Empty { get; } = new(null, SearchComparison.Contains, SearchTarget.Default, false);

        public SearchComparison Comparison { get; }

        public SearchTarget Target { get; }

        public bool Invert { get; }

        public bool IsEmpty => this.text.Length == 0;

        /// <summary>
        /// Why the regular expression is invalid; null when the search is usable. An invalid search hides nothing.
        /// </summary>
        public string? Error { get; }

        public bool Matches(InstalledApp app)
        {
            if (this.IsEmpty || this.Error is not null)
                return true;

            var found = GetValues(app, this.Target).Any(this.MatchesValue);

            return found != this.Invert;
        }

        public static IEnumerable<string> GetValues(InstalledApp app, SearchTarget target)
        {
            switch (target)
            {
                case SearchTarget.Name:
                    return [app.Name];

                case SearchTarget.Publisher:
                    return [app.Publisher];

                case SearchTarget.Version:
                    return [app.Version];

                case SearchTarget.InstallLocation:
                    return [app.InstallLocation];

                case SearchTarget.UninstallCommand:
                    return [app.UninstallString, app.QuietUninstallString];

                case SearchTarget.RegistryKey:
                    return [app.RegistryPath];

                case SearchTarget.Comment:
                    return [app.Comment];

                case SearchTarget.ProductCode:
                    return [app.ProductCode];

                case SearchTarget.Everything:
                    return
                    [
                        app.Name, app.Publisher, app.Version, app.InstallLocation, app.UninstallString,
                        app.QuietUninstallString, app.ModifyPath, app.RegistryPath, app.Comment, app.ProductCode,
                        app.UninstallerLocation, app.InstallSource, app.AboutUrl, app.UninstallerKind, app.Architecture,
                    ];

                default:
                    return [app.Name, app.Publisher, app.InstallLocation];
            }
        }

        private bool MatchesValue(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            const StringComparison ignoreCase = StringComparison.CurrentCultureIgnoreCase;

            switch (this.Comparison)
            {
                case SearchComparison.AnyWord:
                    return this.words.Any(word => value.Contains(word, ignoreCase));

                case SearchComparison.Equals:
                    return value.Trim().Equals(this.text, ignoreCase);

                case SearchComparison.StartsWith:
                    return value.TrimStart().StartsWith(this.text, ignoreCase);

                case SearchComparison.EndsWith:
                    return value.TrimEnd().EndsWith(this.text, ignoreCase);

                case SearchComparison.Regex:
                    return this.MatchesRegex(value);

                default:
                    return value.Contains(this.text, ignoreCase);
            }
        }

        private bool MatchesRegex(string value)
        {
            try
            {
                return this.regex!.IsMatch(value);
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }
    }
}