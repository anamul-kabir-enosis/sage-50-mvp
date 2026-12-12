using System.Collections.Generic;
using NUnit.Framework;
using Workshop.Contracts.Interop;

namespace Workshop.Core.Tests.Interop
{
    [TestFixture]
    [Category("Unit")]
    public class StartInfoParserTests
    {
        [Test]
        [Description("US1-AC5")]
        public void Parse_ReservedCompanyArgument_IsAcceptedWithoutEffect()
        {
            var warnings = new List<string>();

            StartInfo info = StartInfoParser.Parse(new[] { "--company", "ALDER" }, true, null, warnings);

            Assert.That(info, Is.Not.Null, "RED: no StartInfo returned");
            Assert.That(info.ReservedCompanyCode, Is.EqualTo("ALDER"), "RED: reserved company not kept");
            Assert.That(info.SelfTest, Is.False);
            Assert.That(warnings, Is.Empty, "RED: --company must not produce a warning");
        }

        [Test]
        [Description("US1-AC6")]
        public void Parse_UnknownArgument_ReportsWarningAndContinues()
        {
            var warnings = new List<string>();

            StartInfo info = StartInfoParser.Parse(new[] { "--bogus", "--company", "ALDER" }, true, null, warnings);

            Assert.That(info, Is.Not.Null, "RED: parsing stopped at the unknown argument");
            Assert.That(warnings, Has.Count.EqualTo(1), "RED: expected one warning");
            Assert.That(warnings[0], Does.Contain("--bogus"), "RED: warning does not name the argument");
            Assert.That(info.ReservedCompanyCode, Is.EqualTo("ALDER"), "RED: arguments after the unknown one were lost");
        }
    }
}
