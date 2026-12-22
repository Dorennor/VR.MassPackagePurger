using VR.MassPackagePurger.Common.Paths;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    /// <summary>
    /// "Is this inside that folder" decides what belongs to an app, so its edge cases come first.
    /// </summary>
    public class PathTextTests
    {
        [TestCase(@"C:\Program Files\Contoso", @"C:\Program Files\Contoso\bin\app.exe", true)]
        [TestCase(@"C:\Program Files\Contoso\", @"c:\program files\contoso\Data", true)]
        [TestCase("C:/Program Files/Contoso", @"C:\Program Files\Contoso\Data", true)]
        [TestCase(@"""C:\Program Files\Contoso""", @"C:\Program Files\Contoso\x", true)]
        [TestCase(@"C:\Contoso", @"C:\Contoso\", true)]
        [TestCase(@"C:\Program Files\Contoso", @"C:\Program Files\Contoso Two\app.exe", false)]
        [TestCase(@"C:\Program Files\Contoso", @"C:\Program Files", false)]
        [TestCase(@"HKEY_LOCAL_MACHINE\SOFTWARE\Contoso", @"HKEY_LOCAL_MACHINE\SOFTWARE\ContosoX", false)]
        [TestCase(null, @"C:\x", false)]
        [TestCase(@"C:\x", null, false)]
        [TestCase("", @"C:\x", false)]
        [TestCase(@"""  """, @"C:\x", false)]
        public void IsInside(string? folder, string? path, bool expected)
        {
            Assert.That(PathText.IsInside(folder, path), Is.EqualTo(expected));
        }

        [TestCase(@"C:\Program Files\Contoso", @"c:\program files\contoso\", true)]
        [TestCase(@"""C:\Program Files\Contoso""", @"C:\Program Files\Contoso", true)]
        [TestCase(@"C:\Program Files\Contoso", @"C:\Program Files\Contoso2", false)]
        [TestCase("", "", false)]
        public void AreEqual(string one, string other, bool expected)
        {
            Assert.That(PathText.AreEqual(one, other), Is.EqualTo(expected));
        }

        [TestCase(@"C:\Program Files\Contoso\uninst.exe", "uninst.exe")]
        [TestCase(@"C:\Program Files\Contoso\", "Contoso")]
        [TestCase("uninst.exe", "")]
        public void GetName(string path, string expected)
        {
            Assert.That(PathText.GetName(path), Is.EqualTo(expected));
        }

        [TestCase(@"C:\Contoso\", @"\Data\", @"C:\Contoso\Data")]
        [TestCase(@"C:\Contoso", @"D:\Other", @"D:\Other")]
        [TestCase(@"C:\Contoso", "", @"C:\Contoso")]
        [TestCase("", "Data", "Data")]
        public void Combine(string folder, string name, string expected)
        {
            Assert.That(PathText.Combine(folder, name), Is.EqualTo(expected));
        }

        [TestCase("a<b>c:d", "a_b_c_d")]
        [TestCase("a<>b", "a_b")]
        [TestCase("name...", "name_")]
        [TestCase("ok name.txt", "ok name.txt")]
        public void ToFileName(string name, string expected)
        {
            Assert.That(PathText.ToFileName(name), Is.EqualTo(expected));
        }
    }
}
