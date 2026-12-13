using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Workshop.Data.Migrations
{
    /// <summary>One numbered script of a migration set.</summary>
    public sealed class Migration
    {
        /// <summary>Creates a migration from the script text.</summary>
        public Migration(int version, string name, string sql)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (sql == null)
            {
                throw new ArgumentNullException(nameof(sql));
            }

            Version = version;
            Name = name;
            Sql = sql.TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n');
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Sql));
                Checksum = string.Concat(hash.Select(b => b.ToString("x2")));
            }
        }

        /// <summary>Position in the set, from 1.</summary>
        public int Version { get; }

        /// <summary>Name part of the script file.</summary>
        public string Name { get; }

        /// <summary>The script with the BOM removed and LF line endings.</summary>
        public string Sql { get; }

        /// <summary>SHA-256 of <see cref="Sql"/>, lowercase hex.</summary>
        public string Checksum { get; }
    }
}
