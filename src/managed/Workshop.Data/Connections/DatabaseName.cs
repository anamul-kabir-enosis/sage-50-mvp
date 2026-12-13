using System;

namespace Workshop.Data.Connections
{
    /// <summary>The only way to name a database: lowercase [a-z0-9_], 1..63 characters.</summary>
    public sealed class DatabaseName : IEquatable<DatabaseName>
    {
        private DatabaseName(string value)
        {
            Value = value;
        }

        public string Value { get; }

        public static bool TryCreate(string text, out DatabaseName name, out string error)
        {
            name = null;
            error = Validate(text);
            if (error != null)
            {
                return false;
            }

            name = new DatabaseName(text);
            return true;
        }

        public static DatabaseName Create(string text)
        {
            DatabaseName name;
            string error;
            if (!TryCreate(text, out name, out error))
            {
                throw new ArgumentException(error, nameof(text));
            }

            return name;
        }

        public string QuotedIdentifier()
        {
            return "\"" + Value + "\"";
        }

        private static string Validate(string text)
        {
            const string form = "use 1 to 63 characters of a-z, 0-9 and _";
            if (string.IsNullOrEmpty(text))
            {
                return "Database name is empty: " + form + ".";
            }

            foreach (var c in text)
            {
                var allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!allowed)
                {
                    return "Database name contains the character '" + c + "': " + form + ".";
                }
            }

            if (text.Length > 63)
            {
                return "Database name has " + text.Length + " characters: " + form + ".";
            }

            return null;
        }

        public bool Equals(DatabaseName other)
        {
            return other != null && string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as DatabaseName);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }

        public override string ToString()
        {
            return Value;
        }
    }
}
