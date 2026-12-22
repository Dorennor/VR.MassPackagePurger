/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's StoreAppHelper NativeMethods
    (SHLoadIndirectString) as the IResourceStrings adapter, with a source-generated P/Invoke.
*/

using System.Runtime.InteropServices;

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// Resource strings through the shell's SHLoadIndirectString ("@{file.pri? ms-resource://...}").
    /// </summary>
    public sealed partial class ShellResourceStrings : IResourceStrings
    {
        private const int BufferLength = 1024;

        /// <inheritdoc />
        public unsafe string Load(string priPath, string resourceKey)
        {
            var source = $"@{{{priPath}? {resourceKey}}}";
            var buffer = stackalloc char[BufferLength];
            buffer[0] = '\0';
            SHLoadIndirectString(source, buffer, BufferLength, IntPtr.Zero);

            return new string(buffer);
        }

        [LibraryImport("shlwapi.dll", StringMarshalling = StringMarshalling.Utf16)]
        private static unsafe partial int SHLoadIndirectString(string pszSource, char* pszOutBuf, int cchOutBuf, IntPtr ppvReserved);
    }
}