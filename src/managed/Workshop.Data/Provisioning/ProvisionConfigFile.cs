using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>Reads the flat app config that dev-setup writes. The config holds no secret; the caller supplies the password.</summary>
    public static class ProvisionConfigFile
    {
        private const int SupportedSchemaVersion = 1;

        public static ConnectionSettings Read(string path, string password, out DatabaseName catalog)
        {
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The app config is missing. Run dev-setup first.");
            }

            string text = File.ReadAllText(path, Encoding.UTF8);
            if (ReadNumber(text, "schemaVersion") != SupportedSchemaVersion)
            {
                throw new InvalidOperationException("The app config schema version is not supported.");
            }

            var settings = new ConnectionSettings
            {
                Host = ReadString(text, "host"),
                Port = ReadNumber(text, "port"),
                Role = ReadString(text, "provisioningRole"),
                Password = password,
            };
            catalog = DatabaseName.Create(ReadString(text, "catalogDatabase"));
            return settings;
        }

        private static string ReadString(string text, string key)
        {
            Match match = Regex.Match(text, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"\\\\]*)\"");
            if (!match.Success)
            {
                throw new InvalidOperationException("The app config has no value for " + key + ".");
            }

            return match.Groups[1].Value;
        }

        private static int ReadNumber(string text, string key)
        {
            Match match = Regex.Match(text, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?\\d+)");
            int value;
            if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                throw new InvalidOperationException("The app config has no number for " + key + ".");
            }

            return value;
        }
    }
}
