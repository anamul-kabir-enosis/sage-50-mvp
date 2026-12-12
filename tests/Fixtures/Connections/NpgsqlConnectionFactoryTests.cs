using System;
using System.Net;
using System.Net.Sockets;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;

namespace Workshop.Data.Tests.Connections
{
    [TestFixture]
    public class NpgsqlConnectionFactoryTests
    {
        [Test]
        [Category("Unit")]
        [Description("US4-AC1")]
        public void BuildConnectionString_WsaCatalog_TargetsWsaCatalog()
        {
            var settings = new ConnectionSettings { Host = "localhost", Port = 5432, Role = "workshop_app", Password = "x" };
            var text = NpgsqlConnectionFactory.BuildConnectionString(settings, DatabaseName.Create("wsa_catalog"));
            var parsed = new NpgsqlConnectionStringBuilder(text);
            Assert.That(parsed.Database, Is.EqualTo("wsa_catalog"));
            Assert.That(parsed.Username, Is.EqualTo("workshop_app"));
            Assert.That(parsed.Port, Is.EqualTo(5432));
        }

        private static ConnectionSettings Throwaway(int? port = null)
        {
            return new ConnectionSettings
            {
                Host = Environment.GetEnvironmentVariable("WSA_PG_HOST") ?? "localhost",
                Port = port ?? int.Parse(Environment.GetEnvironmentVariable("WSA_PG_PORT") ?? "5432"),
                Role = "workshop_app",
                Password = "wrong-" + Guid.NewGuid().ToString("N")
            };
        }

        private static int ClosedPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static DbConnectionException OpenFailure(ConnectionSettings settings)
        {
            return Assert.Throws<DbConnectionException>(() => NpgsqlConnectionFactory.Open(settings, DatabaseName.Create("wsa_catalog")));
        }

        [Test]
        [Category("Integration")]
        [Description("US3-AC5")]
        public void Open_WrongPasswordThenClosedPort_AreAuthFailedThenDbUnavailableNeverDriverMissing()
        {
            var auth = OpenFailure(Throwaway());
            var down = OpenFailure(Throwaway(ClosedPort()));

            Assert.That(auth.Kind, Is.EqualTo(ConnectionErrorKind.AuthFailed));
            Assert.That(down.Kind, Is.EqualTo(ConnectionErrorKind.DbUnavailable));
            Assert.That(auth.Message, Is.Not.EqualTo(down.Message));
            Assert.That(auth.Message + down.Message, Does.Not.Contain("ODBC driver"));
        }

        [Test]
        [Category("Integration")]
        [Description("US3-AC6")]
        public void Open_WrongPassword_IsAuthFailedNamingRoleWithoutPassword()
        {
            var settings = Throwaway();
            var failure = OpenFailure(settings);

            Assert.That(failure.Kind, Is.EqualTo(ConnectionErrorKind.AuthFailed));
            Assert.That(failure.Message, Does.Contain("\"workshop_app\""));
            Assert.That(failure.Message, Does.Not.Contain(settings.Password));
            Assert.That(failure.ToString(), Does.Not.Contain(settings.Password));
        }

        [Test]
        [Category("Integration")]
        [Description("US3-AC7")]
        public void Open_ClosedPort_IsDbUnavailableNamingHostAndPort()
        {
            var settings = Throwaway(ClosedPort());
            var failure = OpenFailure(settings);

            Assert.That(failure.Kind, Is.EqualTo(ConnectionErrorKind.DbUnavailable));
            Assert.That(failure.Message, Does.Contain(settings.Host + ":" + settings.Port));
            Assert.That(failure.Message, Does.Not.Contain(settings.Password));
        }
    }
}
