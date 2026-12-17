using NUnit.Framework;
using Workshop.Data.Migrations;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class CreatorRecordTests
    {
        private const string Insert =
            "INSERT INTO company_creator_record (company_id, operation_id, database_name) "
            + "VALUES ('c3f6c619-76c0-4ce8-ab6c-80052b2fdd22', '3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f', '{0}')";

        [Test]
        [Description("CC-1, G-1: the creator record keeps the operation and the database it created")]
        public void CreatorRecord_Written_ReadsBackByDatabaseName()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.Execute(string.Format(Insert, "wsa_c_alder"));

                Assert.That(
                    company.Rows("SELECT company_id::text || '|' || operation_id::text || '|' || database_name FROM company_creator_record WHERE database_name = 'wsa_c_alder'"),
                    Is.EqualTo(new[] { "c3f6c619-76c0-4ce8-ab6c-80052b2fdd22|3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f|wsa_c_alder" }));
            }
        }

        [Test]
        [Description("CC-1: a database has one creator")]
        public void CreatorRecord_Second_IsRejected()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.Execute(string.Format(Insert, "wsa_c_alder"));

                company.RejectedByConstraint(string.Format(Insert, "wsa_c_alder"), "23505", "uq_company_creator_record_single");
            }
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t 　")]
        [Description("CC-1: a blank database name is no creator record")]
        public void CreatorRecord_BlankDatabaseName_IsRejected(string name)
        {
            using (var company = MigratedDatabase.Company())
            {
                company.RejectedByConstraint(string.Format(Insert, name), "23514", "ck_company_creator_record_database_name");
            }
        }

        [Test]
        [Description("CC-1: the company set ends at the supported version and a fresh record table is empty")]
        public void CompanyMigration_Applied_ReachesSupportedVersionAndLeavesRecordEmpty()
        {
            using (var company = MigratedDatabase.Company())
            {
                Assert.That(company.Rows("SELECT count(*) FROM company_creator_record"), Is.EqualTo(new[] { "0" }));
                Assert.That(company.Rows("SELECT max(version) FROM schema_migrations"), Is.EqualTo(new[] { MigrationRunner.SupportedSchemaVersion.ToString() }));
            }
        }

        [Test]
        [Description("CC-1: the table made before the first migration and the table made by V003 are the same")]
        public void CreatorRecord_BootstrapBeforeMigration_MatchesMigratedTableAndMigrates()
        {
            const string columns = "SELECT attname || ' ' || format_type(atttypid, atttypmod) || ' ' || attnotnull::text FROM pg_attribute "
                + "WHERE attrelid = 'company_creator_record'::regclass AND attnum > 0 ORDER BY attnum";
            const string constraints = "SELECT conname || ' ' || pg_get_constraintdef(oid) FROM pg_constraint "
                + "WHERE conrelid = 'company_creator_record'::regclass ORDER BY 1";
            const string indexes = "SELECT indexname || ' ' || indexdef FROM pg_indexes WHERE tablename = 'company_creator_record' ORDER BY 1";

            using (var migrated = MigratedDatabase.Company())
            using (var bootstrapped = MigratedDatabase.Empty())
            {
                bootstrapped.Execute(CompanyProvisionerSql.EnsureCreatorRecordTable);
                bootstrapped.Execute(string.Format(Insert, "wsa_c_alder"));

                Assert.That(bootstrapped.Rows(columns), Is.EqualTo(migrated.Rows(columns)));
                Assert.That(bootstrapped.Rows(constraints), Is.EqualTo(migrated.Rows(constraints)));
                Assert.That(bootstrapped.Rows(indexes), Is.EqualTo(migrated.Rows(indexes)));

                Assert.That(new MigrationRunner().Run(bootstrapped.Connection, MigrationSet.Company), Is.EqualTo(new[] { 1, 2, 3 }));
                Assert.That(bootstrapped.Rows("SELECT database_name FROM company_creator_record"), Is.EqualTo(new[] { "wsa_c_alder" }));
            }
        }

        [Test]
        [Description("CC-1: the setup role may insert and read the record, not change or remove it")]
        public void SetupRole_AfterAppRoleMigration_CanInsertAndReadButNotUpdateOrDelete()
        {
            using (var company = MigratedDatabase.Empty())
            {
                var app = company.OpenAsAppRole();
                new MigrationRunner().Run(app, MigrationSet.Company);

                Assert.That(Privilege(app, "workshop_provisioner", "company_creator_record", "INSERT"), Is.True);
                Assert.That(Privilege(app, "workshop_provisioner", "company_creator_record", "SELECT"), Is.True);
                Assert.That(Privilege(app, "workshop_provisioner", "company_creator_record", "UPDATE"), Is.False);
                Assert.That(Privilege(app, "workshop_provisioner", "company_creator_record", "DELETE"), Is.False);
            }
        }

        [Test]
        [Description("CC-1, FR-002: the reader view shows the session-open columns and not the creator pointer")]
        public void CompanyCatalogReader_Migrated_ShowsReadyCompanyWithoutPointer()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.Execute(RecordSql.Company(provisioningOperationId: "'3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f'", status: "provisioning"));

                Assert.That(
                    catalog.Rows("SELECT string_agg(column_name, ',' ORDER BY ordinal_position) FROM information_schema.columns WHERE table_name = 'company_catalog_reader'"),
                    Is.EqualTo(new[] { "company_id,code,display_name,first_posting_date,status,database_name,schema_version" }));
                Assert.That(
                    catalog.Rows("SELECT code || '|' || status || '|' || database_name FROM company_catalog_reader"),
                    Is.EqualTo(new[] { "ALDER|provisioning|wsa_test_alder" }));
            }
        }

        [Test]
        [Description("CC-1: the app role reads the view and nothing else of the catalog")]
        public void CompanyCatalogReader_AppRole_HasSelectOnlyOnTheView()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                Assert.That(Privilege(catalog.Connection, "workshop_app", "company_catalog_reader", "SELECT"), Is.True);
                Assert.That(Privilege(catalog.Connection, "workshop_app", "company_catalog_reader", "INSERT"), Is.False);
                Assert.That(Privilege(catalog.Connection, "workshop_app", "company_catalog_reader", "UPDATE"), Is.False);
                Assert.That(Privilege(catalog.Connection, "workshop_app", "company_catalog_reader", "DELETE"), Is.False);
                Assert.That(Privilege(catalog.Connection, "workshop_app", "company", "SELECT"), Is.False);
            }
        }

        private static bool Privilege(Npgsql.NpgsqlConnection connection, string role, string table, string privilege)
        {
            using (var command = new Npgsql.NpgsqlCommand("SELECT has_table_privilege(@role, @table, @privilege)", connection))
            {
                command.Parameters.AddWithValue("role", role);
                command.Parameters.AddWithValue("table", table);
                command.Parameters.AddWithValue("privilege", privilege);
                return (bool)command.ExecuteScalar();
            }
        }
    }
}
