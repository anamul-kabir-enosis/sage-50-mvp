using System;
using System.IO;
using System.Text;
using Workshop.Core.Company;
using Workshop.Data.Connections;

namespace Workshop.Data.Provisioning
{
    /// <summary>
    /// Production composition of the provisioner for the bridge export. Settings come from the dev-setup app config,
    /// the password from the environment (never printed), and the FR-013 log goes to the app log folder.
    /// </summary>
    public static class ProvisioningEntry
    {
        public const string PasswordVariable = "WSA_PROVISIONER_PASSWORD";

        public static ProvisionResult Provision(ProvisionRequest request, IProvisionProgress progress, ISessionTokenValidator tokens)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            string appFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkshopAccounting");
            string password = Environment.GetEnvironmentVariable(PasswordVariable);
            if (string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException("The provisioner password is not set.");
            }

            DatabaseName catalog;
            ConnectionSettings settings = ProvisionConfigFile.Read(Path.Combine(appFolder, "config.json"), password, out catalog);
            string logPath = Path.Combine(appFolder, "logs", "provisioning.log");
            var log = new ProvisionLog(line => AppendLine(logPath, line));

            return Provisioner.Create(settings, catalog, new NoProvisionFaultPoints(), log, progress, tokens).Provision(request);
        }

        private static void AppendLine(string path, string line)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.AppendAllText(path, line + Environment.NewLine, new UTF8Encoding(false));
        }
    }
}
