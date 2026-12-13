namespace Workshop.Data.Connections
{
    public sealed class ConnectionSettings
    {
        public string Host = "localhost";
        public int Port = 5432;
        public string Role;
        public string Password;
        public int ConnectTimeoutSeconds = 5;
        public string SessionTimeZone;
    }
}
