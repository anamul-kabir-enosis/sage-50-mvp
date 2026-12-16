using System.IO;
using System.Text;
using NUnit.Framework;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class ReleaseFaultPointScanTests
    {
        private static readonly string[] FaultPointNames =
        {
            "provision.after_create_db",
            "provision.before_ready",
            "provision.migrate",
            "provision.validate",
        };

        [Test]
        [Description("PO-10, US5-AC8: the Release binary holds no fault-point name")]
        public void Release_Assembly_ContainsNoFaultPointNames()
        {
            string testDirectory = Path.GetDirectoryName(typeof(ReleaseFaultPointScanTests).Assembly.Location);
            string releasePath = Path.GetFullPath(Path.Combine(testDirectory, "..", "Release", "Workshop.Data.dll"));

            Assert.That(File.Exists(releasePath), Is.True, "RED: Release Workshop.Data.dll not found at " + releasePath + "; build Release first");

            byte[] bytes = File.ReadAllBytes(releasePath);
            string asciiText = Encoding.ASCII.GetString(bytes);
            string utf16Text = Encoding.Unicode.GetString(bytes);

            foreach (string name in FaultPointNames)
            {
                Assert.That(asciiText.Contains(name), Is.False, "RED: fault-point name found in Release binary (ASCII): " + name);
                Assert.That(utf16Text.Contains(name), Is.False, "RED: fault-point name found in Release binary (UTF-16): " + name);
            }
        }
    }
}
