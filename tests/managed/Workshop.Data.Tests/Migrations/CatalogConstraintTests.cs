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
