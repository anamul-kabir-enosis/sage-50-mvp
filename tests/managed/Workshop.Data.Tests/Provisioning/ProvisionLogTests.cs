using System;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionLogTests
    {
        [Test]
        [Description("PO-14, FR-013, SC-006: timestamp, operation, code, step, outcome, category, leftover")]
        public void Format_Line_HasFieldsInSpecOrder()
        {
            var operationId = new Guid("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b");
            var logEvent = new ProvisionLogEvent(
                new DateTime(2026, 12, 16, 9, 30, 15, 123, DateTimeKind.Utc),
                operationId,
                "ALDER",
                "reserve",
                "ok",
                null,
                null);

            string[] fields = ProvisionLog.FormatLine(logEvent).Split('\t');

            Assert.That(fields, Has.Length.EqualTo(7), "RED: log line does not have seven fields");
            Assert.That(fields[0], Is.EqualTo("2026-12-16T09:30:15.123Z"), "RED: timestamp field");
            Assert.That(fields[1], Is.EqualTo("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b"), "RED: operation identity field");
            Assert.That(fields[2], Is.EqualTo("ALDER"), "RED: code field");
            Assert.That(fields[3], Is.EqualTo("reserve"), "RED: step field");
            Assert.That(fields[4], Is.EqualTo("ok"), "RED: outcome field");
            Assert.That(fields[5], Is.EqualTo("-"), "RED: category field when none");
            Assert.That(fields[6], Is.EqualTo("-"), "RED: leftover field when none");
        }

        [Test]
        [Description("FR-013: a failure line names the category and the leftover database")]
        public void Format_FailureLine_NamesCategoryAndLeftover()
        {
            var operationId = new Guid("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b");
            var logEvent = new ProvisionLogEvent(
                new DateTime(2026, 12, 16, 9, 31, 0, 0, DateTimeKind.Utc),
                operationId,
                "ALDER",
                "clean up the database",
                "failed",
                ProvisionCategory.DatabaseCreationFailed,
                "wsa_c_0123456789abcdef0123456789abcdef");

            string[] fields = ProvisionLog.FormatLine(logEvent).Split('\t');

            Assert.That(fields, Has.Length.EqualTo(7), "RED: log line does not have seven fields");
            Assert.That(fields[4], Is.EqualTo("failed"), "RED: outcome field");
            Assert.That(fields[5], Is.EqualTo("DatabaseCreationFailed"), "RED: category field");
            Assert.That(fields[6], Is.EqualTo("wsa_c_0123456789abcdef0123456789abcdef"), "RED: leftover field");
        }
    }
}
