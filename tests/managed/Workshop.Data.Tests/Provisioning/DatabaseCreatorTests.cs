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
    }
}
