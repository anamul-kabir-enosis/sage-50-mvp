using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Connections;
using Workshop.Data.Migrations;
using Workshop.Data.Tests.Fixtures;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Migrations.Support
{
    /// <summary>A throw-away database, empty or migrated, that is dropped on dispose.</summary>
    internal sealed class MigratedDatabase : IDisposable
    {
        private readonly PgTestDatabase database;
        private readonly List<NpgsqlConnection> connections = new List<NpgsqlConnection>();

        private MigratedDatabase()
        {
            database = PgTestDatabase.Create(ProofEnvironment.Provisioner());
            try
            {
                Connection = Open();
            }
            catch
            {
                database.Dispose();
                throw;
            }
        }

        public string Name => database.Name.Value;

        /// <summary>The provisioner's connection.</summary>
        public NpgsqlConnection Connection { get; }

        public static MigratedDatabase Empty()
        {
            return new MigratedDatabase();
        }

        public static MigratedDatabase Catalog()
        {
            return Migrated(() => MigrationSet.Catalog);
        }

        public static MigratedDatabase Company()
        {
            return Migrated(() => MigrationSet.Company);
        }

        public NpgsqlConnection Open()
        {
            return Track(OpenAs(ProofEnvironment.Provisioner()));
        }

        /// <summary>The product path of provisioning: CREATE on public is granted, then the app role connects.</summary>
        public NpgsqlConnection OpenAsAppRole()
        {
            Execute("GRANT CREATE ON SCHEMA public TO workshop_app");
            return Track(OpenAs(ProofEnvironment.App()));
        }

        public int Execute(string sql, params NpgsqlParameter[] parameters)
        {
            using (var command = new NpgsqlCommand(sql, Connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteNonQuery();
            }
        }

        /// <summary>The first column of every row, as invariant text.</summary>
        public List<string> Rows(string sql, params NpgsqlParameter[] parameters)
        {
            var rows = new List<string>();
            using (var command = new NpgsqlCommand(sql, Connection))
            {
                command.Parameters.AddRange(parameters);
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        rows.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture));
                    }
                }
            }

            return rows;
        }

        /// <summary>Structure and data of schema public, to show that nothing changed.</summary>
        public string Snapshot()
        {
            const string structure =
                "SELECT 'rel ' || relkind::text || ' ' || relname FROM pg_class WHERE relnamespace = 'public'::regnamespace "
                + "UNION ALL SELECT 'col ' || table_name || '.' || column_name || ' ' || data_type || ' ' || is_nullable FROM information_schema.columns WHERE table_schema = 'public' "
                + "UNION ALL SELECT 'con ' || conname || ' ' || pg_get_constraintdef(oid) FROM pg_constraint WHERE connamespace = 'public'::regnamespace "
                + "UNION ALL SELECT 'trg ' || tgname FROM pg_trigger WHERE NOT tgisinternal "
                + "UNION ALL SELECT 'fn ' || proname || ' ' || md5(prosrc) FROM pg_proc WHERE pronamespace = 'public'::regnamespace "
                + "ORDER BY 1";
            var lines = Rows(structure);
            foreach (var table in Rows("SELECT quote_ident(relname) FROM pg_class WHERE relnamespace = 'public'::regnamespace AND relkind = 'r' ORDER BY relname"))
            {
                // The identifier comes from the server's own catalog, quoted by the server.
                lines.AddRange(Rows("SELECT '" + table.Replace("'", "''") + " ' || row_to_json(t)::text FROM public." + table + " t ORDER BY 1"));
            }

            return string.Join("\n", lines);
        }

        public void LoadReferenceData()
        {
            var script = RepositoryFiles.ReadText("db/fixtures/reference_workflow.sql");
            try
            {
                Execute(script);
            }
            catch (PostgresException)
            {
                // The script opens its own transaction, which a failed statement leaves open.
                Execute("ROLLBACK");
                throw;
            }
        }

        /// <summary>
        /// Arrange rows: a company identity, C100, V200, P300 and the posted invoice SI-1001 with its stock movements and
        /// journals. For a migrated company database that holds no reference data.
        /// </summary>
        public void SeedPostedSale(
            string code = "ALDER",
            string companyId = "c3f6c619-76c0-4ce8-ab6c-80052b2fdd22",
            string displayName = "Alder Workshop")
        {
            // Every argument is a constant of a test.
            var identity = "INSERT INTO schema_info (version, company_id) VALUES (2, '" + companyId + "');"
                + "INSERT INTO company_profile (company_id, code, display_name, first_posting_date) VALUES ('"
                + companyId + "', '" + code + "', '" + displayName + "', '2026-01-01');";
            InOneTransaction(identity + OpeningStockRows + SaleRows);
        }

        /// <summary>The rows of SI-1001 only, for a database that already holds C100 and P300.</summary>
        public void SeedSale()
        {
            InOneTransaction(SaleRows);
        }

        private void InOneTransaction(string sql)
        {
            using (var transaction = Connection.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                Execute(sql);
                transaction.Commit();
            }
        }

        private const string OpeningStockRows = @"
INSERT INTO customer (code, name, billing_address, terms_days) VALUES ('C100', 'Finch Studio', '18 Meadow Way', 30);
INSERT INTO vendor (code, name, email, terms_days) VALUES ('V200', 'Kite Supply', 'orders@kite-supply.example', 15);
INSERT INTO item (code, description, primary_vendor_id, selling_price, standard_cost)
    SELECT 'P300', 'Poster Board', vendor_id, 12.50, 5.00 FROM vendor WHERE code = 'V200';
INSERT INTO inventory_balance (item_id, qty_on_hand) SELECT item_id, 8 FROM item WHERE code = 'P300';
INSERT INTO stock_movement (item_id, movement_type, qty_delta, unit_cost, source_type, source_id, posted_at)
    SELECT item_id, 'OPENING', 10, 5.00, 'OPENING_STOCK', item_id::text, '2026-01-01T00:00:00Z' FROM item WHERE code = 'P300';
INSERT INTO journal_entry (entry_date, source_type, source_id)
    SELECT '2026-01-01', 'OPENING_STOCK', item_id::text FROM item WHERE code = 'P300';
INSERT INTO journal_line (journal_id, account_id, debit, credit)
    SELECT j.journal_id, m.account_id, v.debit, v.credit
    FROM (VALUES ('INVENTORY', 50.00, 0.00), ('OPENING_BALANCE', 0.00, 50.00)) AS v (role, debit, credit)
    JOIN journal_entry j ON j.source_type = 'OPENING_STOCK'
    JOIN account_mapping m ON m.role = v.role;
";

        private const string SaleRows = @"
INSERT INTO sales_invoice (invoice_id, reference, reference_norm, customer_id, posting_date, due_date,
        terms_days_snapshot, billing_address_snapshot, total, save_operation_id, request_hash)
    SELECT '0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1', 'SI-1001', 'SI-1001', customer_id, '2026-03-05', '2026-04-04',
        30, billing_address, 25.00, '1a2b3c4d-5e6f-4a1b-9c2d-3e4f5a6b7c8d', 'seed-si-1001'
    FROM customer WHERE code = 'C100';
INSERT INTO sales_invoice_line (invoice_id, line_no, item_id, description_snapshot, quantity,
        unit_price_snapshot, unit_cost_snapshot, line_total)
    SELECT '0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1', 1, item_id, description, 2, 12.50, 5.00, 25.00 FROM item WHERE code = 'P300';
INSERT INTO stock_movement (item_id, movement_type, qty_delta, unit_cost, source_type, source_id)
    SELECT item_id, 'SALE', -2, 5.00, 'SALES_INVOICE', '0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1' FROM item WHERE code = 'P300';
INSERT INTO journal_entry (entry_date, source_type, source_id)
    VALUES ('2026-03-05', 'SALES_INVOICE', '0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1');
INSERT INTO journal_line (journal_id, account_id, debit, credit)
    SELECT j.journal_id, m.account_id, v.debit, v.credit
    FROM (VALUES ('AR', 25.00, 0.00), ('SALES', 0.00, 25.00), ('COGS', 10.00, 0.00), ('INVENTORY', 0.00, 10.00))
        AS v (role, debit, credit)
    JOIN journal_entry j ON j.source_type = 'SALES_INVOICE'
    JOIN account_mapping m ON m.role = v.role;
";

        public void RejectedByConstraint(string sql, string sqlState, string constraint)
        {
            Assert.That(Rejected(sql, sqlState).ConstraintName, Is.EqualTo(constraint));
        }

        /// <summary>For a row that several foreign keys refer to; the server reports whichever it checks first.</summary>
        public void RejectedByAnyConstraint(string sql, string sqlState, params string[] constraints)
        {
            Assert.That(constraints, Does.Contain(Rejected(sql, sqlState).ConstraintName));
        }

        /// <summary>Every statement is accepted and the commit is refused, leaving nothing.</summary>
        public void RejectedAtCommit(string sql, string sqlState, string rule)
        {
            var before = Snapshot();
            using (var transaction = Connection.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                Execute(sql);
                var failure = Assert.Throws<PostgresException>(() => transaction.Commit());
                Assert.That(failure.SqlState, Is.EqualTo(sqlState), failure.MessageText);
                Assert.That(failure.MessageText, Does.Contain(rule));
            }

            Assert.That(Snapshot(), Is.EqualTo(before));
        }

        public void RejectedByColumn(string sql, string sqlState, string column)
        {
            Assert.That(Rejected(sql, sqlState).ColumnName, Is.EqualTo(column));
        }

        /// <summary>For trigger rules, whose name a psqlODBC caller sees only in the message.</summary>
        public void RejectedByMessage(string sql, string sqlState, string rule)
        {
            Assert.That(Rejected(sql, sqlState).MessageText, Does.Contain(rule));
        }

        public void Dispose()
        {
            // The drop ends only the provisioner's sessions, so every pool is emptied first.
            foreach (var connection in Enumerable.Reverse(connections))
            {
                connection.Close();
                NpgsqlConnection.ClearPool(connection);
                connection.Dispose();
            }

            database.Dispose();
        }

        private static MigratedDatabase Migrated(Func<MigrationSet> set)
        {
            var migrated = Empty();
            try
            {
                new MigrationRunner().Run(migrated.Connection, set());
                return migrated;
            }
            catch
            {
                migrated.Dispose();
                throw;
            }
        }

        private NpgsqlConnection OpenAs(ConnectionSettings settings)
        {
            return NpgsqlConnectionFactory.Open(settings, database.Name);
        }

        private NpgsqlConnection Track(NpgsqlConnection connection)
        {
            connections.Add(connection);
            return connection;
        }

        private PostgresException Rejected(string sql, string sqlState)
        {
            var before = Snapshot();
            var failure = Assert.Throws<PostgresException>(() => Execute(sql));
            Assert.That(failure.SqlState, Is.EqualTo(sqlState), failure.MessageText);
            Assert.That(Snapshot(), Is.EqualTo(before));
            return failure;
        }
    }
}
