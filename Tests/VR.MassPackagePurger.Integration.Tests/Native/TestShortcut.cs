using System.Runtime.InteropServices;

using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    /// <summary>
    /// Creates .lnk files through the shell's Unicode interface: WScript.Shell refuses names outside the system code page.
    /// </summary>
    internal static class TestShortcut
    {
        public static unsafe void Create(string path, string target, string arguments = "")
        {
            var link = new ShellLink();

            try
            {
                fixed (char* targetText = target, argumentsText = arguments, pathText = path)
                {
                    ((IShellLinkW)link).SetPath(targetText);
                    ((IShellLinkW)link).SetArguments(argumentsText);
                    ((IPersistFile)link).Save(pathText, true);
                }
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
        }
    }
}
