using System;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Connections
{
    [TestFixture]
    [Category("Unit")]
    public class DiagnosticsSelfTestCompareTests
    {
        private static ProofRow Original()
        {
            return new ProofRow { Id = 1, Label = "ALDER", Amount = 12.50m, Created = new DateTime(2026, 1, 1) };
        }

        [Test]
        [Description("US2-AC1")]
        public void Compare_AllThreeAgree_ReportsMatch()
        {
            var result = DiagnosticsSelfTest.Compare(Original(), "WSA-PROOF|1|ALDER|12.50|2026-01-01");

            Assert.That(result.IsMatch, Is.True);
            Assert.That(result.Report, Is.EqualTo("MATCH"));
        }

        [TestCase("WSA-PROOF|2|ALDER|12.50|2026-01-01", "MISMATCH field=id expected=1 npgsql=1 ado=2")]
        [TestCase("WSA-PROOF|1|BIRCH|12.50|2026-01-01", "MISMATCH field=label expected=ALDER npgsql=ALDER ado=BIRCH")]
        [TestCase("WSA-PROOF|1|ALDER|12.51|2026-01-01", "MISMATCH field=amount expected=12.50 npgsql=12.50 ado=12.51")]
        [TestCase("WSA-PROOF|1|ALDER|12.5|2026-01-01", "MISMATCH field=amount expected=12.50 npgsql=12.50 ado=12.5")]
        [TestCase("WSA-PROOF|1|ALDER|12.50|2025-12-31", "MISMATCH field=created expected=2026-01-01 npgsql=2026-01-01 ado=2025-12-31")]
        [Description("US2-AC2")]
        public void Compare_OneFieldDiffers_NamesThatFieldAndTheValues(string adoLine, string report)
        {
            var result = DiagnosticsSelfTest.Compare(Original(), adoLine);

            Assert.That(result.IsMatch, Is.False);
            Assert.That(result.Report, Is.EqualTo(report));
        }

        [Test]
        [Description("US2-AC2")]
        public void Compare_TwoFieldsDiffer_ListsBoth()
        {
            var npgsql = Original();
            npgsql.Label = "BIRCH";

            var result = DiagnosticsSelfTest.Compare(npgsql, "WSA-PROOF|1|ALDER|12.51|2026-01-01");

            Assert.That(result.Report, Is.EqualTo(
                "MISMATCH field=label expected=ALDER npgsql=BIRCH ado=ALDER" + Environment.NewLine +
                "MISMATCH field=amount expected=12.50 npgsql=12.50 ado=12.51"));
        }
    }
}
