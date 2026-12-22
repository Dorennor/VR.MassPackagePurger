/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Win32;

using VR.MassPackagePurger.Logging;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.ApplicationInstallationAndServicing;

namespace VR.MassPackagePurger.Native.Installer
{
    /// <summary>
    /// Which files every MSI product installed. Reading it takes a moment, so one copy is shared by a whole scan and
    /// <see cref="Reload"/> starts a fresh one for the next.
    /// </summary>
    public sealed class InstallerComponents
    {
        private const string UserDataPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Installer\UserData";

        /// <summary>
        /// Long enough to leave out drive roots, which some packages list as their component.
        /// </summary>
        private const int MinPathLength = 4;

        /// <summary>
        /// More readers only wait for each other: the registry is slower with 24 of them than with 4.
        /// </summary>
        private const int MaxReaders = 4;

        private const int IdBufferLength = 39;
        private const int PathBufferLength = 1024;

        private static Lazy<InstallerComponents> current = new(Load);

        private readonly ILookup<Guid, ComponentRecord> byProduct;

        private InstallerComponents(IEnumerable<ComponentRecord> records)
        {
            this.byProduct = records.ToLookup(record => record.Product);
        }

        public static InstallerComponents Current => Volatile.Read(ref current).Value;

        /// <summary>
        /// Reads the components again in the background; <see cref="Current"/> waits for the result.
        /// </summary>
        public static void Reload()
        {
            var fresh = new Lazy<InstallerComponents>(Load);
            Volatile.Write(ref current, fresh);
            Task.Run(() => fresh.Value);
        }

        /// <summary>
        /// Full paths of the product's installed files and folders in a fixed order, or null when Windows Installer lists no components for it.
        /// </summary>
        public IReadOnlyCollection<string>? GetFiles(Guid product)
        {
            if (!this.byProduct.Contains(product))
                return null;

            var files = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var record in this.byProduct[product])
            {
                var path = GetPath(record);

                if (path is not null && path.Length >= MinPathLength && !IsRegistryPath(path))
                    files.Add(path);
            }

            return files;
        }

        /// <summary>
        /// Understands the plain forms of the registry data: empty (not installed locally), "C:\?dir\file", "C:\dir\file" and
        /// "22:\Key\Value" (a registry value). Assemblies ("&lt;", "&gt;") and other forms return false: only the API knows them.
        /// </summary>
        internal static bool TryReadPath(string data, out string? path)
        {
            path = null;

            if (data.Length == 0)
                return true;

            if (data.Length >= MinPathLength && char.IsLetter(data[0]) && data[1] == ':' && data[2] == '\\')
            {
                path = data;

                if (data[3] == '?')
                    path = data.Remove(3, 1);

                return true;
            }

            if (data.Length >= MinPathLength && IsRegistryPath(data))
            {
                path = data;

                return true;
            }

            return false;
        }

        private static bool IsRegistryPath(string path)
        {
            return char.IsDigit(path[0]) && char.IsDigit(path[1]) && path[2] == ':';
        }

        private static InstallerComponents Load()
        {
            var watch = Stopwatch.StartNew();
            var records = TryReadRegistry() ?? ReadFromApi();
            AppLog.For(typeof(InstallerComponents)).LogDebug("[Timing] {Count} MSI components took {Milliseconds} ms", records.Count, watch.ElapsedMilliseconds);

            return new InstallerComponents(records);
        }

        /// <summary>
        /// Windows Installer keeps every component with its products in the registry: one pass there replaces an API call per
        /// component (seconds). Null when that data can't be read.
        /// </summary>
        private static IReadOnlyCollection<ComponentRecord>? TryReadRegistry()
        {
            try
            {
                using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var userData = machine.OpenSubKey(UserDataPath);

                if (userData is null)
                    return null;

                var records = new ConcurrentBag<ComponentRecord>();

                foreach (var user in userData.GetSubKeyNames())
                    ReadUserComponents(machine, $@"{UserDataPath}\{user}\Components", records);

                if (records.IsEmpty)
                    return null;

                return [.. records.GroupBy(record => record.Component).AsParallel().Select(ChooseOwner)];
            }
            catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or AggregateException)
            {
                AppLog.For(typeof(InstallerComponents)).LogWarning("MSI components can't be read from the registry, using the MSI API: {Reason}", ex.Message);

                return null;
            }
        }

        /// <summary>
        /// Tens of thousands of small keys: read in parallel, each worker with its own handle to the parent key.
        /// </summary>
        private static void ReadUserComponents(RegistryKey machine, string path, ConcurrentBag<ComponentRecord> records)
        {
            using var components = machine.OpenSubKey(path);

            if (components is null)
                return;

            Parallel.ForEach(
                Partitioner.Create(components.GetSubKeyNames(), true),
                new ParallelOptions { MaxDegreeOfParallelism = MaxReaders },
                () => machine.OpenSubKey(path),
                (name, _, parent) =>
                {
                    ReadComponent(parent, name, records);

                    return parent;
                },
                parent => parent?.Dispose());
        }

        private static void ReadComponent(RegistryKey? parent, string name, ConcurrentBag<ComponentRecord> records)
        {
            if (!PackedGuid.TryUnpack(name, out var component))
                return;

            using var key = parent?.OpenSubKey(name);

            if (key is null)
                return;

            foreach (var packedProduct in key.GetValueNames())
            {
                // An empty id marks shared system components that no product owns.
                if (!PackedGuid.TryUnpack(packedProduct, out var product) || product == Guid.Empty)
                    continue;

                var data = key.GetValue(packedProduct, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                records.Add(new ComponentRecord(component, product, data));
            }
        }

        /// <summary>
        /// Several products can share a component; Windows Installer names one of them as its owner.
        /// </summary>
        private static ComponentRecord ChooseOwner(IGrouping<Guid, ComponentRecord> sharing)
        {
            var records = sharing.ToList();

            if (records.Count == 1 || GetOwner(sharing.Key) is not { } owner)
                return records[0];

            return records.Find(record => record.Product == owner) ?? new ComponentRecord(sharing.Key, owner, null);
        }

        private static IReadOnlyCollection<ComponentRecord> ReadFromApi()
        {
            return [.. EnumerateComponents()
                .AsParallel()
                .Select(component => (Component: component, Owner: GetOwner(component)))
                .Where(pair => pair.Owner is not null)
                .Select(pair => new ComponentRecord(pair.Component, pair.Owner!.Value, null))];
        }

        private static List<Guid> EnumerateComponents()
        {
            var components = new List<Guid>();
            Span<char> buffer = stackalloc char[IdBufferLength];

            for (var index = 0u; ; index++)
            {
                var result = (WIN32_ERROR)PInvoke.MsiEnumComponents(index, buffer);

                // Some products return this for a broken component; the ones after it are fine.
                if (result == WIN32_ERROR.ERROR_BAD_CONFIGURATION)
                    continue;

                if (result != WIN32_ERROR.ERROR_SUCCESS)
                    return components;

                if (Guid.TryParse(buffer[..^1], out var component))
                    components.Add(component);
            }
        }

        private static Guid? GetOwner(Guid component)
        {
            Span<char> buffer = stackalloc char[IdBufferLength];

            if (PInvoke.MsiGetProductCode(FormatId(component), buffer) != (uint)WIN32_ERROR.ERROR_SUCCESS)
                return null;

            if (Guid.TryParse(buffer[..^1], out var product))
                return product;

            return null;
        }

        private static string? GetPath(ComponentRecord record)
        {
            if (record.Data is not null && TryReadPath(record.Data, out var path))
                return path;

            Span<char> buffer = stackalloc char[PathBufferLength];
            var length = (uint)buffer.Length;
            var state = PInvoke.MsiGetComponentPath(FormatId(record.Product), FormatId(record.Component), buffer, ref length);

            if (state != INSTALLSTATE.INSTALLSTATE_LOCAL)
                return null;

            return buffer[..(int)length].ToString();
        }

        private static string FormatId(Guid id)
        {
            return id.ToString("B").ToUpperInvariant();
        }
    }
}