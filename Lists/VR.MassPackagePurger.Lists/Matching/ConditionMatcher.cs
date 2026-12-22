/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.RegularExpressions;

using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Lists.Matching
{
    /// <summary>
    /// Tests apps against one condition.
    /// </summary>
    internal sealed class ConditionMatcher
    {
        private const StringComparison IgnoreCase = StringComparison.InvariantCultureIgnoreCase;

        /// <summary>
        /// List files come from anywhere: a pattern that takes too long decides nothing instead of hanging the app.
        /// </summary>
        private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

        private readonly ListCondition condition;
        private readonly IReadOnlyList<ListProperty> properties;
        private readonly string[] words;
        private readonly Regex? pattern;

        public ConditionMatcher(ListCondition condition)
        {
            this.condition = condition;
            this.properties = GetProperties(condition.TargetId);
            this.words = condition.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

            if (condition.Comparison == SearchComparison.Regex)
                this.pattern = TryCreatePattern(condition.Text);
        }

        /// <summary>
        /// Null when nothing can be decided: the condition is off or empty, its pattern is invalid or the app has no such value.
        /// </summary>
        public bool? Test(AppEntry app)
        {
            if (!this.condition.Enabled || this.condition.Text.Length == 0)
                return null;

            if (this.condition.Comparison == SearchComparison.Regex && this.pattern is null)
                return null;

            var values = this.properties.Select(property => property.Read(app)).OfType<string>().Where(value => value.Length > 0).ToList();

            if (values.Count == 0)
                return null;

            try
            {
                return values.Any(this.IsMatch) != this.condition.Invert;
            }
            catch (RegexMatchTimeoutException)
            {
                return null;
            }
        }

        private static IReadOnlyList<ListProperty> GetProperties(string targetId)
        {
            if (ListProperty.Find(targetId) is { } property)
                return [property];

            return [.. ListProperty.All.Where(candidate => !candidate.HasChoices)];
        }

        private static Regex? TryCreatePattern(string text)
        {
            try
            {
                return new Regex(text, RegexOptions.CultureInvariant, PatternTimeout);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private bool IsMatch(string value)
        {
            var text = this.condition.Text;

            switch (this.condition.Comparison)
            {
                case SearchComparison.Equals:
                    return value.Equals(text, IgnoreCase);

                case SearchComparison.AnyWord:
                    return this.words.Any(word => value.Contains(word, IgnoreCase));

                case SearchComparison.StartsWith:
                    return value.StartsWith(text, IgnoreCase);

                case SearchComparison.EndsWith:
                    return value.EndsWith(text, IgnoreCase);

                case SearchComparison.Regex:
                    return this.pattern!.IsMatch(value);

                default:
                    return value.Contains(text, IgnoreCase);
            }
        }
    }
}
