using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class CatalogConstraintTests
    {
        private const string OtherId = "9d8c7b6a-5f4e-4d3c-8b2a-190807060504";
        private const string Operation = "'3c4d5e6f-7081-4c3d-9e4f-5a6b7c8d9e0f'";

        [Test]
        [Description("US2-AC2")]
        public void CompanyCode_DuplicateInOtherCasing_IsRejected()
        {
            RejectSecond(RecordSql.Company("alder", OtherId, "wsa_test_other"), "23514", "ck_company_code_form");
        }

        [Test]
        [Description("US2-AC14")]
        public void CompanyCode_Identical_IsRejected()
        {
            RejectSecond(RecordSql.Company("ALDER", OtherId, "wsa_test_other"), "23505", "uq_company_code");
        }

        [Test]
        [Description("US2-AC15")]
        public void DatabaseName_SharedByTwoCompanies_IsRejected()
        {
            RejectSecond(RecordSql.Company("BIRCH", OtherId), "23505", "uq_company_database_name");
        }

        [Test]
        public void CompanyCode_HeldByRetiredCompany_IsRejected()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.Execute(RecordSql.Company(status: "retired"));

                catalog.RejectedByConstraint(RecordSql.Company("ALDER", OtherId, "wsa_test_other"), "23505", "uq_company_code");
            }
        }

        [Test]
        public void ProvisioningOperation_Reused_IsRejected()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.Execute(RecordSql.Company(provisioningOperationId: Operation));

                catalog.RejectedByConstraint(
                    RecordSql.Company("BIRCH", OtherId, "wsa_test_other", provisioningOperationId: Operation),
                    "23505",
                    "uq_company_provisioning_operation_id");
            }
        }

        [TestCase("alder", "23514", "ck_company_code_form")]
        [TestCase("AB", "23514", "ck_company_code_form")]
        [TestCase("1ALDER", "23514", "ck_company_code_form")]
        [TestCase("AL-DER", "23514", "ck_company_code_form")]
        [TestCase("ABCDEFGHIJKLMNOPQ", "22001", null)]
        [Description("US4-AC5")]
        public void CompanyCode_OutsideForm_IsRejected(string code, string sqlState, string constraint)
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                // The 17-character code is stopped by varchar(16) before any check runs.
                catalog.RejectedByConstraint(RecordSql.Company(code), sqlState, constraint);
            }
        }

        [TestCase("catalog company", "ck_company_company_id_fixed")]
        [TestCase("schema_info", "ck_schema_info_company_id_fixed")]
        [TestCase("company_profile", "ck_company_profile_company_id_fixed")]
        public void CompanyIdentity_Change_IsRejected(string record, string rule)
        {
            var isCatalog = record == "catalog company";
            using (var database = isCatalog ? MigratedDatabase.Catalog() : MigratedDatabase.Company())
            {
                if (isCatalog)
                {
                    database.Execute(RecordSql.Company());
                }
                else
                {
                    database.SeedPostedSale();
                }

                database.RejectedByMessage(
                    "UPDATE " + (isCatalog ? "company" : record) + " SET company_id = '" + OtherId + "'",
                    "23514",
                    rule);
            }
        }

        [Test]
        public void CompanyUpdate_SetsUpdatedAt()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.Execute(RecordSql.Company());
                var created = catalog.Rows("SELECT updated_at::text FROM company");

                catalog.Execute("UPDATE company SET display_name = 'Alder Works', updated_at = '2000-01-01T00:00:00Z'");

                Assert.That(catalog.Rows("SELECT updated_at > created_at FROM company"), Is.EqualTo(new[] { "True" }));
                Assert.That(catalog.Rows("SELECT updated_at::text FROM company"), Is.Not.EqualTo(created));
            }
        }

        [Test]
        public void DatabaseName_Blank_IsRejected()
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.RejectedByConstraint(RecordSql.Company(databaseName: "  "), "23514", "ck_company_database_name");
            }
        }

        private static void RejectSecond(string sql, string sqlState, string constraint)
        {
            using (var catalog = MigratedDatabase.Catalog())
            {
                catalog.Execute(RecordSql.Company());

                catalog.RejectedByConstraint(sql, sqlState, constraint);
            }
        }
    }
}
