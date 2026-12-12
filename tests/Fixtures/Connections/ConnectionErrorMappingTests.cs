using System;
using System.Linq;
using System.Net.Sockets;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Connections
{
    [TestFixture]
    public class ConnectionErrorMappingTests
    {
        private const string ThrowAway = "zq-throwaway-7731";

        private static PostgresException Pg(string sqlState, string text)
        {
            return new PostgresException(text, "FATAL", "FATAL", sqlState);
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC5")]
        public void Map_AnyNpgsqlFailure_IsNeverDriverMissing()
        {
            Assert.That(Enum.GetNames(typeof(ConnectionErrorKind)), Does.Not.Contain("DriverMissing"));

            var samples = new Exception[]
            {
                Pg("28P01", "password authentication failed"),
                Pg("28000", "no pg_hba.conf entry"),
                Pg("57P03", "the database system is starting up"),
                Pg("3D000", "database does not exist"),
                new NpgsqlException("x", new SocketException()),
                new NpgsqlException("x", new TimeoutException()),
                new InvalidOperationException("unrelated")
            };
            var allowed = new[] { ConnectionErrorKind.AuthFailed, ConnectionErrorKind.DbUnavailable, ConnectionErrorKind.Other };
            foreach (var sample in samples)
            {
                Assert.That(allowed, Does.Contain(ConnectionError.Map(sample)), sample.GetType().Name);
            }
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC6")]
        public void Map_InvalidPasswordSqlState_IsAuthFailedAndRedactsPassword()
        {
            var failure = Pg("28P01", "password authentication failed, Password=" + ThrowAway + ";");

            Assert.That(ConnectionError.Map(failure), Is.EqualTo(ConnectionErrorKind.AuthFailed));
            Assert.That(ConnectionError.Map(Pg("28000", "x")), Is.EqualTo(ConnectionErrorKind.AuthFailed));

            var redacted = ConnectionError.Redact(failure.Message + " literal " + ThrowAway, ThrowAway);
            Assert.That(redacted, Does.Not.Contain(ThrowAway));
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC6")]
        public void Redact_PasswordKeyValues_AreStrippedWithoutSecretList()
        {
            var text = ConnectionError.Redact("Host=h;Password=abc def;Username=u; password=zzz", null);
            Assert.That(text, Does.Not.Contain("abc def"));
            Assert.That(text, Does.Not.Contain("zzz"));
            Assert.That(text, Does.Contain("Username=u"));
            Assert.That(ConnectionError.Redact(null, ThrowAway), Is.EqualTo(string.Empty));
            Assert.That(ConnectionError.Redact("keep", string.Empty), Is.EqualTo("keep"));
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC6")]
        public void FactoryRedact_ContractSignature_StripsPassword()
        {
            Assert.That(NpgsqlConnectionFactory.Redact("a " + ThrowAway + " b", ThrowAway), Is.EqualTo("a *** b"));
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC7")]
        public void Map_SocketFailure_IsDbUnavailable()
        {
            Assert.That(ConnectionError.Map(new NpgsqlException("x", new SocketException())), Is.EqualTo(ConnectionErrorKind.DbUnavailable));
            Assert.That(ConnectionError.Map(new NpgsqlException("x", new TimeoutException())), Is.EqualTo(ConnectionErrorKind.DbUnavailable));
            Assert.That(ConnectionError.Map(new NpgsqlException("x", new InvalidOperationException("y", new System.IO.IOException()))), Is.EqualTo(ConnectionErrorKind.DbUnavailable));
            Assert.That(ConnectionError.Map(Pg("57P03", "starting up")), Is.EqualTo(ConnectionErrorKind.DbUnavailable));
        }

        [Test]
        [Category("Unit")]
        [Description("US3-AC4")]
        public void Map_MissingDatabaseAndUnknownFailures_AreOther()
        {
            Assert.That(ConnectionError.Map(Pg("3D000", "database \"nope\" does not exist")), Is.EqualTo(ConnectionErrorKind.Other));
            Assert.That(ConnectionError.Map(new InvalidOperationException("unrelated")), Is.EqualTo(ConnectionErrorKind.Other));
            Assert.That(ConnectionError.Map(new NpgsqlException("plain")), Is.EqualTo(ConnectionErrorKind.Other));
        }
    }
}
