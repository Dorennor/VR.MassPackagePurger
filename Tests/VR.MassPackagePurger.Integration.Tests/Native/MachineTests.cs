using System.Diagnostics;
using System.Runtime.InteropServices;

using VR.MassPackagePurger.Native.Errors;
using VR.MassPackagePurger.Native.Processes;
using VR.MassPackagePurger.Native.Shell;

using Windows.Win32.System.Restore;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    public class MachineTests
    {
        /// <summary>
        /// BCU declared these with gaps and read a wrong restore point number.
        /// </summary>
        [Test]
        public void RestorePointData_HasNoGaps()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Marshal.SizeOf<STATEMGRSTATUS>(), Is.EqualTo(12));
                Assert.That((int)Marshal.OffsetOf<STATEMGRSTATUS>("llSequenceNumber"), Is.EqualTo(4));
            });
        }

        [Test]
        public void ChildProcess_IsFound()
        {
            var start = new ProcessStartInfo("cmd.exe", "/c pause") { RedirectStandardInput = true, CreateNoWindow = true };
            using var child = Process.Start(start)!;

            try
            {
                Assert.That(ProcessTree.GetChildIds(Environment.ProcessId, child.StartTime), Does.Contain(child.Id));
            }
            finally
            {
                child.Kill();
                child.WaitForExit();
            }

            Assert.That(ProcessTree.GetChildIds(Environment.ProcessId, DateTime.MinValue), Does.Not.Contain(child.Id));
        }

        /// <summary>
        /// A new process can get the id of an ended one whose children still run: they are older than their "parent". The
        /// NSIS helper once took such a stranger for the uninstaller.
        /// </summary>
        [Test]
        public void OlderProcess_IsNoChild()
        {
            var start = new ProcessStartInfo("cmd.exe", "/c pause") { RedirectStandardInput = true, CreateNoWindow = true };
            using var child = Process.Start(start)!;

            try
            {
                Assert.That(ProcessTree.GetChildIds(Environment.ProcessId, child.StartTime.AddTicks(1)), Does.Not.Contain(child.Id));
            }
            finally
            {
                child.Kill();
                child.WaitForExit();
            }
        }

        [Test]
        public void Icon_IsExtracted()
        {
            using var icon = AssociatedIcon.Extract(Path.Combine(WindowsFolders.WindowsDirectory, "explorer.exe"));

            Assert.That(icon?.Width, Is.GreaterThan(0));
        }

        [Test]
        public void ErrorCode_ComesFromTheMessageFirst()
        {
            var hidden = new IOException("Removal failed with 0x80073CFA, try again");
            var plain = new IOException("Removal failed", 42);

            Assert.Multiple(() =>
            {
                Assert.That(ErrorCodeText.GetCode(hidden), Is.EqualTo(unchecked((int)0x80073CFA)));
                Assert.That(ErrorCodeText.GetCode(plain), Is.EqualTo(42));
            });
        }
    }
}
