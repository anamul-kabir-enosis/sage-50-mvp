using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionConfigFileTests
    {
        private const string Password = "fixture-password";

        private const string ValidConfig =
            "{\n" +
            "  \"schemaVersion\": 1,\n" +
            "  \"host\": \"localhost\",\n" +
            "  \"port\": 5432,\n" +
            "  \"appRole\": \"workshop_app\",\n" +
            "  \"provisioningRole\": \"workshop_provisioner\",\n" +
            "  \"catalogDatabase\": \"wsa_catalog_wsa08\",\n" +
            "  \"odbcDriver\": \"PostgreSQL Unicode(x64)\"\n" +
            "}\n";

        [Test]
        [Description("US5 managed portion: settings come from the dev-setup app config, the catalog name from catalogDatabase, the password from the caller")]
        public void Read_ValidConfig_ReturnsProvisionerSettingsAndCatalog()
        {
            string path = WriteConfig(ValidConfig);

            DatabaseName catalog;
            ConnectionSettings settings = ProvisionConfigFile.Read(path, Password, out catalog);

            Assert.That(settings.Host, Is.EqualTo("localhost"), "RED: host");
            Assert.That(settings.Port, Is.EqualTo(5432), "RED: port");
            Assert.That(settings.Role, Is.EqualTo("workshop_provisioner"), "RED: provisioning role");
            Assert.That(settings.Password, Is.EqualTo(Password), "RED: password is the caller's value");
            Assert.That(catalog.Value, Is.EqualTo("wsa_catalog_wsa08"), "RED: catalog database");
        }

        [Test]
        [Description("A missing app config is refused with a message that points to dev-setup")]
        public void Read_MissingFile_ThrowsInvalidOperation()
        {
            string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "no-such-config.json");

            DatabaseName catalog;
            var ex = Assert.Throws<InvalidOperationException>(() => ProvisionConfigFile.Read(path, Password, out catalog));

            Assert.That(ex.Message, Does.Contain("dev-setup"), "RED: message names dev-setup");
        }

        [Test]
        [Description("A config of another schema version is refused, not guessed at")]
        public void Read_UnsupportedSchemaVersion_ThrowsInvalidOperation()
        {
            string path = WriteConfig(ValidConfig.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2"));

            DatabaseName catalog;
            Assert.Throws<InvalidOperationException>(() => ProvisionConfigFile.Read(path, Password, out catalog), "RED: schema version");
        }

        [Test]
        [Description("A missing key is named by the key, never by a value")]
        public void Read_MissingProvisioningRole_ThrowsNamingTheKey()
        {
            string path = WriteConfig(ValidConfig.Replace("\"provisioningRole\": \"workshop_provisioner\",\n", string.Empty));

            DatabaseName catalog;
            var ex = Assert.Throws<InvalidOperationException>(() => ProvisionConfigFile.Read(path, Password, out catalog));

            Assert.That(ex.Message, Does.Contain("provisioningRole"), "RED: message names the key");
            Assert.That(ex.Message, Does.Not.Contain(Password), "RED: password never appears in a message");
        }

        private static string WriteConfig(string content)
        {
            string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, Guid.NewGuid().ToString("N") + ".json");
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }
    }
}
