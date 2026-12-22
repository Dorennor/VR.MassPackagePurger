/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted.
*/

using System;
using System.Collections.Generic;
using System.Linq;

namespace Klocman.Extensions
{
    public static class CollectionExtensions
    {
        private static readonly Random R = new();

        /// <summary>
        /// Move item at specified index to a new index
        /// </summary>
        public static void Move<T>(this IList<T> list, int oldIndex, int newIndex)
        {
            var item = list[oldIndex];
            list.RemoveAt(oldIndex);
            list.Insert(newIndex, item);
        }

        /// <summary>
        ///     Usually faster than calling Count() and comparing, at worst it's about the same.
        ///     It enumerates at most (count + 1) elements from the collection.
        /// </summary>
        /// <param name="collection">Collection to count against</param>
        /// <param name="count">Count to compare to.</param>
        public static bool CountEquals<T>(this IEnumerable<T> collection, int count)
        {
            if (collection is ICollection<T> col)
                return col.Count == count;

            using (var enumerator = collection.GetEnumerator())
            {
                var i = 0;
                while (enumerator.MoveNext())
                {
                    i++;
                    if (i > count)
                        return false;
                }
                return i == count;
            }
        }

        /// <summary>
        /// Run distinct using the specified equality comparator
        /// </summary>
        public static IEnumerable<TSource> Distinct<TSource>(this IEnumerable<TSource> source,
            Func<TSource, TSource, bool> equalityComparator)
        {
            var seenItems = new List<TSource>();
            foreach (var item in source)
            {
                if (seenItems.Any(x => equalityComparator(item, x))) continue;

                seenItems.Add(item);
                yield return item;
            }
        }

        /// <summary>
        ///     Run the specified action on all members of the collection as they are enumerated.
        ///     Action will be executed for each enumeration over the element (lazy evaluation).
        /// </summary>
        /// <typeparam name="T">Type that is being iterated over</typeparam>
        /// <param name="collection">Base enumerable</param>
        /// <param name="action">Action to run on all of the enumerated members</param>
        /// <returns>Enumerator</returns>
        public static IEnumerable<T> DoForEach<T>(this IEnumerable<T> collection, Action<T> action)
        {
            foreach (var item in collection)
            {
                action(item);
                yield return item;
            }
        }

        /// <summary>
        ///     Run the specified action on all members of the collection. The collection is enumerated in process.
        /// </summary>
        /// <typeparam name="T">Type that is being iterated over</typeparam>
        /// <param name="collection">Base enumerable</param>
        /// <param name="action">Action to run on all of the members</param>
        public static void ForEach<T>(this IEnumerable<T> collection, Action<T> action)
        {
            foreach (var item in collection)
                action(item);
        }

        /// <summary>
        ///     Remove all items that are contained in the supplied collection.
        /// </summary>
        /// <param name="collection">Collection to remove items from</param>
        /// <param name="items">Collection with items to remove.</param>
        public static void RemoveAll<T>(this IList<T> collection, IEnumerable<T> items)
        {
            foreach (var item in items)
            {
                if (collection.Contains(item))
                    collection.Remove(item);
            }
        }

        /// <summary>
        ///     Remove all items for which the predicate returns true.
        /// </summary>
        /// <param name="collection">Collection to remove items from</param>
        /// <param name="predicate">Predicate used to choose items to remove.</param>
        public static void RemoveAll<T>(this IList<T> collection, Func<T, bool> predicate)
        {
            foreach (var item in collection.Where(predicate).ToArray())
                collection.Remove(item);
        }

        /// <summary>
        ///     Create a new sub array starting at specified index and spanning a number of positions.
        /// </summary>
        /// <param name="data">Source array</param>
        /// <param name="index">Starting index.</param>
        /// <param name="length">How many items to take after the index (including the item at index).</param>
        public static T[] SubArray<T>(this T[] data, int index, int length)
        {
            var result = new T[length];
            Array.Copy(data, index, result, 0, length);
            return result;
        }

        /// <summary>
        /// Check if any element of the collection equals to the supplied string value.
        /// </summary>
        public static bool Contains(this IEnumerable<string> data, string value, StringComparison options)
        {
            return data.Any(x => x.Equals(value, options));
        }
    }
}