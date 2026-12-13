using System;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Proof
{
    [TestFixture]
    [Category("Integration")]
    [NonParallelizable]
    public class DateFormatTests
    {
        [TestCase("Etc/GMT+12")]
        [TestCase("Etc/GMT-14")]
        [Description("US2-AC5")]
        public void Proof_TimeZoneUtcMinus12AndPlus14_NpgsqlDateUnchanged(string zone)
        {
            var settings = ProofEnvironment.App();
            settings.SessionTimeZone = zone;

            var result = DiagnosticsSelfTest.Run(settings, () => ProofEnvironment.ExpectedLine);

            Assert.That(result.NpgsqlRow.Created, Is.EqualTo(new DateTime(2026, 1, 1)));
            Assert.That(result.Report, Is.EqualTo("MATCH"));
            using (var connection = NpgsqlConnectionFactory.Open(settings, DatabaseName.Create("wsa_proof")))
            using (var command = new NpgsqlCommand("show timezone", connection))
            {
                Assert.That(command.ExecuteScalar(), Is.EqualTo(zone), "the session time zone must be the one under test");
            }
        }
    }
}
