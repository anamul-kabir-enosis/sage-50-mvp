using Npgsql;
using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class WriterRulesTests
    {
        [Description("US4-AC1")]
        [TestCase("customer", " c100")]
        [TestCase("customer", "c100")]
        [TestCase("customer", "C 100")]
        [TestCase("customer", "C_100")]
        [TestCase("customer", "CÉ100")]
        [TestCase("customer", "ABCDEFGHIJ-1234567890")]
        [TestCase("vendor", " c100")]
        [TestCase("vendor", "c100")]
        [TestCase("vendor", "C 100")]
        [TestCase("vendor", "C_100")]
        [TestCase("vendor", "CÉ100")]
        [TestCase("vendor", "ABCDEFGHIJ-1234567890")]
        [TestCase("item", " c100")]
        [TestCase("item", "c100")]
        [TestCase("item", "C 100")]
        [TestCase("item", "C_100")]
        [TestCase("item", "CÉ100")]
        [TestCase("item", "ABCDEFGHIJ-1234567890")]
        [TestCase("account", " c100")]
        [TestCase("account", "c100")]
        [TestCase("account", "C 100")]
        [TestCase("account", "C_100")]
        [TestCase("account", "CÉ100")]
        [TestCase("account", "ABCDEFGHIJ-1234567890")]
        public void Code_NotNormalized_IsRejected(string record, string code)
        {
            var sql = record == "customer" ? RecordSql.Customer(code)
                : record == "vendor" ? RecordSql.Vendor(code)
                : record == "item" ? RecordSql.Item(code)
                : RecordSql.Account(code);
            using (var company = Seeded())
            {
                company.RejectedByConstraint(sql, "23514", "ck_" + record + "_code_form");
            }
        }

        [Test]
        [Description("US4-AC2")]
        public void StaleEdit_OldVersion_ChangesNothing()
        {
            using (var company = Seeded())
            {
                var read = int.Parse(company.Rows("SELECT row_version FROM customer WHERE code = 'C100'")[0]);
                const string save = "UPDATE customer SET name = @name WHERE code = 'C100' AND row_version = @version";

                var first = company.Execute(save, new NpgsqlParameter("name", "First editor"), new NpgsqlParameter("version", read));
                var second = company.Execute(save, new NpgsqlParameter("name", "Second editor"), new NpgsqlParameter("version", read));

                Assert.That(first, Is.EqualTo(1));
                Assert.That(second, Is.EqualTo(0));
                Assert.That(company.Rows("SELECT name FROM customer WHERE code = 'C100'"), Is.EqualTo(new[] { "First editor" }));
            }
        }

        [TestCase("customer", "name = 'New name'", "code = 'C100'")]
        [TestCase("vendor", "name = 'New name'", "code = 'V200'")]
        [TestCase("item", "description = 'New description'", "code = 'P300'")]
        [TestCase("inventory_balance", "qty_on_hand = 8", "true")]
        [Description("US4-AC4")]
        public void RecordVersion_UpdateWithoutVersion_Advances(string table, string change, string row)
        {
            using (var company = Seeded())
            {
                var version = "SELECT row_version FROM " + table + " WHERE " + row;
                var before = int.Parse(company.Rows(version)[0]);

                Assert.That(company.Execute("UPDATE " + table + " SET " + change + " WHERE " + row), Is.EqualTo(1));

                Assert.That(int.Parse(company.Rows(version)[0]), Is.GreaterThan(before));
            }
        }

        [TestCase("company", "UPDATE customer SET code = 'C101' WHERE code = 'C100'", "ck_customer_code_fixed")]
        [TestCase("company", "UPDATE customer SET name = '' WHERE code = 'C100'", "ck_customer_name")]
        [TestCase("company", "UPDATE vendor SET code = 'V201' WHERE code = 'V200'", "ck_vendor_code_fixed")]
        [TestCase("company", "UPDATE vendor SET name = '   ' WHERE code = 'V200'", "ck_vendor_name")]
        [TestCase("company", "UPDATE item SET code = 'P301' WHERE code = 'P300'", "ck_item_code_fixed")]
        [TestCase("company", "UPDATE item SET description = '' WHERE code = 'P300'", "ck_item_description")]
        [TestCase("company", "UPDATE account SET account_code = '1101' WHERE account_code = '1100'", "ck_account_code_fixed")]
        [TestCase("company", "UPDATE account SET name = '' WHERE account_code = '1100'", "ck_account_name")]
        [TestCase("company", "UPDATE company_profile SET code = 'BIRCH'", "ck_company_profile_code_fixed")]
        [TestCase("company", "UPDATE company_profile SET display_name = ''", "ck_company_profile_display_name")]
        [TestCase("catalog", "UPDATE company SET code = 'BIRCH'", "ck_company_code_fixed")]
        [TestCase("catalog", "UPDATE company SET display_name = ''", "ck_company_display_name")]
        [Description("US4-AC3")]
        public void SavedRecord_CodeChangeOrBlankName_IsRejected(string databaseKind, string sql, string rule)
        {
            using (var database = databaseKind == "catalog" ? MigratedDatabase.Catalog() : Seeded())
            {
                if (databaseKind == "catalog")
                {
                    database.Execute(RecordSql.Company());
                }

                // A trigger rule is known to a caller by its message; a check by its constraint name.
                if (rule.EndsWith("_fixed"))
                {
                    database.RejectedByMessage(sql, "23514", rule);
                }
                else
                {
                    database.RejectedByConstraint(sql, "23514", rule);
                }
            }
        }

        [TestCase("al")]
        [TestCase("alder")]
        [TestCase("1ALDER")]
        [TestCase("AL-DER")]
        public void CompanyProfileCode_OutsideForm_IsRejected(string code)
        {
            using (var company = MigratedDatabase.Company())
            {
                company.RejectedByConstraint(
                    "INSERT INTO company_profile (company_id, code, display_name, first_posting_date) "
                    + "VALUES ('c3f6c619-76c0-4ce8-ab6c-80052b2fdd22', '" + code + "', 'Alder Workshop', '2026-01-01')",
                    "23514",
                    "ck_company_profile_code_form");
            }
        }

        private static MigratedDatabase Seeded()
        {
            var company = MigratedDatabase.Company();
            company.SeedPostedSale();
            return company;
        }
    }
}
