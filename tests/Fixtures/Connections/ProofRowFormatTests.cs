using System;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Connections
{
    [TestFixture]
    [Category("Unit")]
    public class ProofRowFormatTests
    {
        [TestCase(1, 1, 1, "0001-01-01")]
        [TestCase(2026, 1, 1, "2026-01-01")]
        [TestCase(2026, 12, 31, "2026-12-31")]
        [TestCase(9999, 12, 31, "9999-12-31")]
        [Description("US2-AC5")]
        public void Format_BoundaryDates_AreDateOnlyInvariant(int year, int month, int day, string text)
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                // Thai culture has another calendar and French a decimal comma: both must be ignored.
                foreach (var culture in new[] { "th-TH", "fr-FR" })
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);
                    var row = new ProofRow { Id = 1, Label = "ALDER", Amount = 12.50m, Created = new DateTime(year, month, day, 23, 59, 59) };

                    Assert.That(row.ToCanonical(), Is.EqualTo("WSA-PROOF|1|ALDER|12.50|" + text), culture);
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [TestCase("12.5")]
        [TestCase("12.500")]
        [TestCase("12")]
        [Description("US2-AC3")]
        public void Format_AmountScaleNotTwo_IsRejected(string amount)
        {
            var row = new ProofRow { Id = 1, Label = "ALDER", Amount = decimal.Parse(amount, CultureInfo.InvariantCulture), Created = new DateTime(2026, 1, 1) };

            Assert.That(() => row.ToCanonical(), Throws.InstanceOf<InvalidOperationException>(), "RED: an amount without scale 2 must be rejected");
        }
    }
}
