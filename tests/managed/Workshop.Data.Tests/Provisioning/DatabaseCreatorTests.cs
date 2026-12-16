using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Workshop.Data.Catalog;
using Workshop.Data.Connections;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class DatabaseCreatorTests
    {
        private const string Database = "wsa_c_c3f6c61976c04ce8ab6c80052b2fdd22";
        private const string OtherDatabase = "wsa_c_00000000000000000000000000000001";
        private static readonly Guid OperationId = new Guid("3f2c9a1e-5b7d-4e8f-9a0b-1c2d3e4f5a6b");
        private static readonly Guid ForeignOperationId = new Guid("9e8d7c6b-5a4f-4e3d-8c2b-1a0f9e8d7c6b");

        [Test]
        [Description("PO-05: CREATE and DROP run on an autocommit admin connection, never inside a transaction")]
        public void AdminConnection_CreateAndDrop_RunOutsideTransaction()
        {
            var name = DatabaseName.Create(Database);
            var admin = new FakeAdminConnection();
            var creator = new DatabaseCreator(admin);

            creator.Create(name);
            creator.Drop(name);

            Assert.That(
                admin.CallLog,
                Is.EqualTo(new[] { "exec CREATE DATABASE \"" + Database + "\"", "exec DROP DATABASE \"" + Database + "\"" }),
                "RED: create and drop statements");

            admin.InTransaction = true;
            Assert.That(() => creator.Create(name), Throws.InvalidOperationException, "RED: create inside a transaction is refused");
            Assert.That(() => creator.Drop(name), Throws.InvalidOperationException, "RED: drop inside a transaction is refused");
            Assert.That(admin.CallLog, Has.Count.EqualTo(2), "RED: nothing runs inside a transaction");
        }

        [Test]
        [Description("PO-04: DROP and catalog statements carry no FORCE and no session termination")]
        public void Sql_DropAndCatalog_HaveNoForceOrTerminate()
        {
            var name = DatabaseName.Create(Database);
            Assert.That(DatabaseCreatorSql.Drop(name), Is.EqualTo("DROP DATABASE \"" + Database + "\""), "RED: drop text");

            var statements = new List<string> { DatabaseCreatorSql.Create(name), DatabaseCreatorSql.Drop(name) };
            foreach (Type holder in new[] { typeof(DatabaseCreatorSql), typeof(CatalogSql), typeof(CompanyProvisionerSql) })
            {
                foreach (FieldInfo field in holder.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (field.IsLiteral && field.FieldType == typeof(string))
                    {
                        statements.Add((string)field.GetRawConstantValue());
                    }
                }
            }

            Assert.That(statements, Has.Count.GreaterThan(10), "RED: statements were collected");
            foreach (string statement in statements)
            {
                Assert.That(Regex.IsMatch(statement, @"\bFORCE\b", RegexOptions.IgnoreCase), Is.False, "RED: FORCE in " + statement);
                Assert.That(statement, Does.Not.Contain("pg_terminate_backend"), "RED: termination in " + statement);
            }
        }

        [Test]
        [Description("FR-011: a database is dropped only when its creator record and name match this attempt")]
        public void DropDatabase_CreatorRecordAndNameMatch_Drops()
        {
            var admin = new FakeAdminConnection();
            var creator = new DatabaseCreator(admin);
            var record = new CreatorRecord { CompanyId = Guid.Empty, OperationId = OperationId, DatabaseName = Database };

            bool dropped = creator.DropOwned(DatabaseName.Create(Database), Database, OperationId, record);

            Assert.That(dropped, Is.True, "RED: owned database is dropped");
            Assert.That(admin.CallLog, Is.EqualTo(new[] { "exec DROP DATABASE \"" + Database + "\"" }), "RED: one DROP statement");
        }

        [Test]
        [Description("PO-03a: a creator record from another operation is refused and nothing is dropped")]
        public void DropDatabase_CreatorRecordDiffers_NeverDrops()
        {
            var admin = new FakeAdminConnection();
            var creator = new DatabaseCreator(admin);
            var foreign = new CreatorRecord { CompanyId = Guid.Empty, OperationId = ForeignOperationId, DatabaseName = Database };

            bool dropped = creator.DropOwned(DatabaseName.Create(Database), Database, OperationId, foreign);

            Assert.That(dropped, Is.False, "RED: differing creator is refused");
            Assert.That(admin.CallLog, Is.Empty, "RED: no DROP runs");
        }

        [Test]
        [Description("PO-03b: a database whose name differs from the row is never dropped, even with a matching creator record")]
        public void DropDatabase_NameDiffers_NeverDrops()
        {
            var admin = new FakeAdminConnection();
            var creator = new DatabaseCreator(admin);
            var record = new CreatorRecord { CompanyId = Guid.Empty, OperationId = OperationId, DatabaseName = Database };

            bool dropped = creator.DropOwned(DatabaseName.Create(Database), OtherDatabase, OperationId, record);

            Assert.That(dropped, Is.False, "RED: name mismatch is refused");
            Assert.That(admin.CallLog, Is.Empty, "RED: no DROP runs");
        }

        [Test]
        [Description("PO-03a: a missing creator record is refused and nothing is dropped")]
        public void DropDatabase_MissingCreatorRecord_NeverDrops()
        {
            var admin = new FakeAdminConnection();
            var creator = new DatabaseCreator(admin);

            bool dropped = creator.DropOwned(DatabaseName.Create(Database), Database, OperationId, null);

            Assert.That(dropped, Is.False, "RED: missing record is refused");
            Assert.That(admin.CallLog, Is.Empty, "RED: no DROP runs");
        }
    }
}
