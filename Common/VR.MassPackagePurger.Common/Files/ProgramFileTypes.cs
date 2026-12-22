/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Common.Files
{
    public static class ProgramFileTypes
    {
        private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".dll", ".sys", ".bat", ".bin", ".cmd", ".com", ".cpl", ".exe", ".gadget", ".inf1", ".ins", ".inx", ".isu", ".job", ".jse", ".lnk",
            ".msc", ".msi", ".msp", ".mst", ".paf", ".pif", ".ps1", ".reg", ".rgs", ".sct", ".shb", ".shs", ".u3p", ".vb", ".vbe", ".vbs",
            ".vbscript", ".ws", ".wsf", ".0xe", ".73k", ".89k", ".a6p", ".ac", ".acc", ".acr", ".actm", ".ahk", ".air", ".app", ".arscript", ".as",
            ".asb", ".awk", ".azw2", ".beam", ".btm", ".cel", ".celx", ".chm", ".cof", ".crt", ".dek", ".dld", ".dmc", ".docm", ".dotm", ".dxl",
            ".ear", ".ebm", ".ebs", ".ebs2", ".ecf", ".eham", ".elf", ".es", ".ex4", ".exopc", ".ezs", ".fas", ".fky", ".fpi", ".frs", ".fxp", ".gs",
            ".ham", ".hms", ".hpf", ".hta", ".iim", ".ipf", ".isp", ".jar", ".js", ".jsx", ".kix", ".lo", ".ls", ".mam", ".mcr", ".mel", ".mpx",
            ".mrc", ".ms", ".mxe", ".nexe", ".obs", ".ore", ".otm", ".pex", ".plx", ".potm", ".ppam", ".ppsm", ".pptm", ".prc", ".pvd", ".pwc",
            ".pyc", ".pyo", ".qpx", ".rbx", ".rox", ".rpj", ".s2a", ".sbs", ".sca", ".scar", ".scb", ".scr", ".script", ".smm", ".spr", ".tcp",
            ".thm", ".tlb", ".tms", ".udf", ".upx", ".url", ".vlx", ".vpm", ".wcm", ".widget", ".wiz", ".wpk", ".wpm", ".xap", ".xbap", ".xlam",
            ".xlm", ".xlsm", ".xltm", ".xqt", ".xys", ".zl9",
        };

        /// <summary>
        /// The file is a program, a library or a script, for Windows or for another program.
        /// </summary>
        /// <param name="extension">With its dot.</param>
        public static bool Contains(string extension)
        {
            return Extensions.Contains(extension);
        }
    }
}
