using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace Workshop.Data.Migrations
{
    /// <summary>The ordered migrations of one kind of database.</summary>
    public sealed class MigrationSet
    {
        /// <summary>Creates a set whose versions are 1..n.</summary>
        public MigrationSet(string name, IEnumerable<Migration> migrations)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (migrations == null)
            {
                throw new ArgumentNullException(nameof(migrations));
            }

            var ordered = migrations.OrderBy(m => m.Version).ToList();
            for (var index = 0; index < ordered.Count; index++)
            {
                if (ordered[index].Version != index + 1)
                {
                    throw new MigrationException(
                        MigrationFailure.MissingVersion,
                        index + 1,
                        "Migration set " + name + " has no version " + (index + 1) + ": versions must run from 1 without gaps or repeats.");
                }
            }

            Name = name;
            Migrations = ordered.AsReadOnly();
        }

        /// <summary>The shipped catalog migrations.</summary>
        public static MigrationSet Catalog => Load("catalog");

        /// <summary>The shipped company migrations.</summary>
        public static MigrationSet Company => Load("company");

        /// <summary>Set name used in refusal messages.</summary>
        public string Name { get; }

        /// <summary>The migrations in version order.</summary>
        public IReadOnlyList<Migration> Migrations { get; }

        /// <summary>The set cut off after <paramref name="version"/>.</summary>
        public MigrationSet UpTo(int version)
        {
            return new MigrationSet(Name, Migrations.Where(m => m.Version <= version));
        }

        // Resource keys are <set>__V<nnn>__<name>, so a new script needs only its .resx entry.
        private static MigrationSet Load(string set)
        {
            var manager = new ResourceManager("Workshop.Data.Migrations.MigrationScripts", typeof(MigrationSet).Assembly);
            var prefix = set + "__V";
            var migrations = new List<Migration>();
            foreach (DictionaryEntry entry in manager.GetResourceSet(CultureInfo.InvariantCulture, true, false))
            {
                var key = (string)entry.Key;
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    var parts = key.Substring(prefix.Length).Split(new[] { "__" }, 2, StringSplitOptions.None);
                    migrations.Add(new Migration(int.Parse(parts[0], CultureInfo.InvariantCulture), parts[1], (string)entry.Value));
                }
            }

            return new MigrationSet(set, migrations);
        }
    }
}
