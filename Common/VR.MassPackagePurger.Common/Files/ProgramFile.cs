/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection.PortableExecutable;

namespace VR.MassPackagePurger.Common.Files
{
    public static class ProgramFile
    {
        /// <summary>
        /// Unknown when the file is no Windows program.
        /// </summary>
        /// <exception cref="IOException">The file can't be read.</exception>
        public static MachineType GetMachine(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            try
            {
                using var reader = new PEReader(stream);

                switch (reader.PEHeaders.CoffHeader.Machine)
                {
                    case Machine.I386:
                        return MachineType.X86;

                    case Machine.Amd64:
                        return MachineType.X64;

                    case Machine.IA64:
                        return MachineType.Ia64;

                    case Machine.Arm64:
                        return MachineType.ARM64;

                    default:
                        return MachineType.Unknown;
                }
            }
            catch (BadImageFormatException)
            {
                return MachineType.Unknown;
            }
        }
    }
}
