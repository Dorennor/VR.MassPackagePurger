/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text;
using System.Xml;
using System.Xml.Serialization;

using VR.MassPackagePurger.Lists.Matching;
using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Lists.Storage
{
    /// <summary>
    /// List files in BCU's .bcul format (XML), so both programs can open them.
    /// </summary>
    internal static class ListFile
    {
        private static readonly XmlSerializer Serializer = new(typeof(StoredList));

        /// <summary>
        /// Without document types a list file can't pull in other files.
        /// </summary>
        private static readonly XmlReaderSettings ReaderSettings = new() { DtdProcessing = DtdProcessing.Prohibit };

        private static readonly XmlWriterSettings WriterSettings = new() { Encoding = Encoding.Unicode, Indent = true };

        private static readonly Dictionary<StoredComparison, SearchComparison> Comparisons = new()
        {
            [StoredComparison.Equals] = SearchComparison.Equals,
            [StoredComparison.Any] = SearchComparison.AnyWord,
            [StoredComparison.Contains] = SearchComparison.Contains,
            [StoredComparison.StartsWith] = SearchComparison.StartsWith,
            [StoredComparison.EndsWith] = SearchComparison.EndsWith,
            [StoredComparison.Regex] = SearchComparison.Regex,
        };

        /// <exception cref="InvalidDataException">The file is not an uninstall list.</exception>
        public static UninstallListDocument Read(string path)
        {
            // Some editors leave invisible characters before the XML, which the parser refuses.
            var text = File.ReadAllText(path).TrimStart('\uFEFF', '\u200B', ' ', '\t', '\r', '\n');

            if (text.Length == 0)
                throw new InvalidDataException("The uninstall list file is empty.");

            try
            {
                using var reader = XmlReader.Create(new StringReader(text), ReaderSettings);

                if (!Serializer.CanDeserialize(reader))
                    throw new InvalidDataException($"The file is not an uninstall list: it does not start with <{StoredList.RootName}>.");

                return ToDocument((StoredList)Serializer.Deserialize(reader)!);
            }
            catch (Exception ex) when (ex is InvalidOperationException or XmlException)
            {
                throw new InvalidDataException($"The uninstall list is damaged: {(ex.InnerException ?? ex).Message}", ex);
            }
        }

        public static void Write(UninstallListDocument list, string path)
        {
            var stored = new StoredList { Enabled = list.Enabled, Filters = [.. list.Filters.Select(ToStored)] };

            using var writer = XmlWriter.Create(path, WriterSettings);
            Serializer.Serialize(writer, stored);
        }

        private static UninstallListDocument ToDocument(StoredList list)
        {
            return new UninstallListDocument { Enabled = list.Enabled, Filters = [.. list.Filters.Select(ToFilter)] };
        }

        private static ListFilter ToFilter(StoredFilter filter)
        {
            return new ListFilter
            {
                Name = filter.Name ?? string.Empty,
                Exclude = filter.Exclude,
                Enabled = filter.Enabled,
                Conditions = [.. filter.ComparisonEntries.Select(ToCondition)],
            };
        }

        private static ListCondition ToCondition(StoredCondition condition)
        {
            return new ListCondition
            {
                Text = condition.FilterText ?? string.Empty,
                Comparison = Comparisons[condition.ComparisonMethod],
                TargetId = ListProperty.Find(condition.TargetPropertyId ?? string.Empty)?.Id ?? string.Empty,
                Invert = condition.InvertResults,
                Enabled = condition.Enabled,
            };
        }

        private static StoredFilter ToStored(ListFilter filter)
        {
            return new StoredFilter
            {
                Name = filter.Name,
                Exclude = filter.Exclude,
                Enabled = filter.Enabled,
                ComparisonEntries = [.. filter.Conditions.Select(ToStored)],
            };
        }

        private static StoredCondition ToStored(ListCondition condition)
        {
            return new StoredCondition
            {
                FilterText = condition.Text,
                ComparisonMethod = Comparisons.First(pair => pair.Value == condition.Comparison).Key,
                TargetPropertyId = condition.TargetId,
                InvertResults = condition.Invert,
                Enabled = condition.Enabled,
            };
        }
    }
}
