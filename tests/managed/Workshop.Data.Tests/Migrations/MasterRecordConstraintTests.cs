using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class MasterRecordConstraintTests
    {
        private const string NotANumber = "'NaN'";

        [TestCase("customer")]
        [TestCase("vendor")]
        [TestCase("item")]
        [TestCase("account")]
        [Description("US2-AC1")]
        public void BusinessCode_DuplicateInRecordType_IsRejected(string record)
        {
            var sql = record == "customer" ? RecordSql.Customer("C100")
                : record == "vendor" ? RecordSql.Vendor("V200")
                : record == "item" ? RecordSql.Item("P300")
                : RecordSql.Account("1100");

            Reject(sql, "23505", "uq_" + record + "_code");
        }

        [TestCase("customer", "366")]
        [TestCase("customer", "-1")]
        [TestCase("vendor", "366")]
        [TestCase("vendor", "-1")]
        [Description("US2-AC3")]
        public void Terms_OutsideRange_IsRejected(string record, string days)
        {
            var sql = record == "customer" ? RecordSql.Customer(termsDays: days) : RecordSql.Vendor(termsDays: days);

            Reject(sql, "23514", "ck_" + record + "_terms_days");
        }

        [TestCase("selling_price", "0.00", "range")]
        [TestCase("selling_price", "-1.00", "range")]
        [TestCase("selling_price", "12.345", "scale")]
        [TestCase("selling_price", "10000000000.00", "range")]
        [TestCase("selling_price", NotANumber, "range")]
        [TestCase("standard_cost", "0.00", "range")]
        [TestCase("standard_cost", "-1.00", "range")]
        [TestCase("standard_cost", "12.345", "scale")]
        [TestCase("standard_cost", "10000000000.00", "range")]
        [TestCase("standard_cost", NotANumber, "range")]
        [Description("US2-AC4")]
        public void PriceOrCost_InvalidAmount_IsRejectedNotRounded(string column, string amount, string rule)
        {
            var sql = column == "selling_price" ? RecordSql.Item(sellingPrice: amount) : RecordSql.Item(standardCost: amount);

            Reject(sql, "23514", "ck_item_" + column + "_" + rule);
        }

        [Test]
        [Description("US2-AC5")]
        public void Stock_ChangeBelowZero_IsRejected()
        {
            using (var company = Seeded())
            {
                company.Execute("UPDATE inventory_balance SET qty_on_hand = 10");

                company.RejectedByConstraint("UPDATE inventory_balance SET qty_on_hand = -1", "23514", "ck_inventory_balance_qty");
            }
        }

        [TestCase("company status", "ck_company_status")]
        [TestCase("account type", "ck_account_account_type")]
        [TestCase("account normal side", "ck_account_normal_side")]
        [TestCase("account mapping role", "ck_account_mapping_role")]
        [TestCase("stock movement type", "ck_stock_movement_movement_type")]
        [TestCase("stock movement source type", "ck_stock_movement_source_type")]
        [TestCase("journal source type", "ck_journal_entry_source_type")]
        [TestCase("invoice status", "ck_sales_invoice_status")]
        [Description("US2-AC17")]
        public void Value_OutsideAllowedSet_IsRejected(string property, string constraint)
        {
            if (property == "company status")
            {
                using (var catalog = MigratedDatabase.Catalog())
                {
                    catalog.RejectedByConstraint(RecordSql.Company(status: "archived"), "23514", constraint);
                }

                return;
            }

            var sql = property == "account type" ? RecordSql.Account(type: "revenue")
                : property == "account normal side" ? RecordSql.Account(normalSide: "both")
                : property == "account mapping role" ? "INSERT INTO account_mapping (role, account_id) SELECT 'TAX', account_id FROM account WHERE account_code = '4000'"
                : property == "stock movement type" ? RecordSql.StockMovement(movementType: "ADJUSTMENT")
                : property == "stock movement source type" ? RecordSql.StockMovement(sourceType: "MANUAL")
                : property == "journal source type" ? RecordSql.JournalEntry(sourceType: "MANUAL")
                : RecordSql.Invoice(status: "'DRAFT'");

            Reject(sql, "23514", constraint);
        }

        [Test]
        public void SchemaVersion_NotPositive_IsRejected()
        {
            Reject("UPDATE schema_info SET version = 0", "23514", "ck_schema_info_version");
        }

        [Test]
        [Description("US2-AC18")]
        public void PostingRole_SecondMapping_IsRejected()
        {
            Reject(
                "INSERT INTO account_mapping (role, account_id) SELECT 'AR', account_id FROM account WHERE account_code = '4000'",
                "23505",
                "pk_account_mapping");
        }

        [TestCase("NULL")]
        [TestCase("''")]
        [TestCase("'   '")]
        [TestCase("E'\\t'")]
        [Description("US2-AC22")]
        public void Customer_WithoutBillingAddress_IsRejected(string billingAddress)
        {
            using (var company = MigratedDatabase.Company())
            {
                var sql = RecordSql.Customer("C100", "Finch Studio", billingAddress);
                if (billingAddress == "NULL")
                {
                    company.RejectedByColumn(sql, "23502", "billing_address");
                }
                else
                {
                    company.RejectedByConstraint(sql, "23514", "ck_customer_billing_address");
                }
            }
        }

        [TestCase("customer terms 0")]
        [TestCase("vendor terms 365")]
        [TestCase("item selling price 0.01")]
        [TestCase("item standard cost maximum")]
        [TestCase("item code of 20 characters")]
        [TestCase("item without primary vendor")]
        [TestCase("company code of 3 characters")]
        [TestCase("company code of 16 characters")]
        [TestCase("invoice reference of 30 characters")]
        [TestCase("inventory balance 0")]
        [Description("US2-AC25")]
        public void Value_OnBoundary_IsStored(string value)
        {
            if (value.StartsWith("company"))
            {
                var code = value.Contains("16") ? "ABCDEFGHIJKLMNOP" : "ABC";
                using (var catalog = MigratedDatabase.Catalog())
                {
                    catalog.Execute(RecordSql.Company(code));

                    Assert.That(catalog.Rows("SELECT code FROM company"), Is.EqualTo(new[] { code }));
                }

                return;
            }

            const string reference = "ABCDEFGHIJ-ABCDEFGHIJ-ABCDEFGH";
            string write;
            string read;
            string expected;
            switch (value)
            {
                case "customer terms 0":
                    write = RecordSql.Customer(termsDays: "0");
                    read = "SELECT terms_days FROM customer WHERE code = 'C101'";
                    expected = "0";
                    break;
                case "vendor terms 365":
                    write = RecordSql.Vendor(termsDays: "365");
                    read = "SELECT terms_days FROM vendor WHERE code = 'V201'";
                    expected = "365";
                    break;
                case "item selling price 0.01":
                    write = RecordSql.Item(sellingPrice: "0.01");
                    read = "SELECT selling_price FROM item WHERE code = 'P301'";
                    expected = "0.01";
                    break;
                case "item standard cost maximum":
                    write = RecordSql.Item(standardCost: "9999999999.99");
                    read = "SELECT standard_cost FROM item WHERE code = 'P301'";
                    expected = "9999999999.99";
                    break;
                case "item code of 20 characters":
                    write = RecordSql.Item("ABCDEFGHIJ-123456789");
                    read = "SELECT code FROM item WHERE code <> 'P300'";
                    expected = "ABCDEFGHIJ-123456789";
                    break;
                case "item without primary vendor":
                    write = RecordSql.Item();
                    read = "SELECT primary_vendor_id IS NULL FROM item WHERE code = 'P301'";
                    expected = "True";
                    break;
                case "invoice reference of 30 characters":
                    write = RecordSql.Invoice(reference: "'" + reference + "'", referenceNorm: "'" + reference + "'");
                    read = "SELECT reference FROM sales_invoice WHERE reference <> 'SI-1001'";
                    expected = reference;
                    break;
                default:
                    write = "UPDATE inventory_balance SET qty_on_hand = 0";
                    read = "SELECT qty_on_hand FROM inventory_balance";
                    expected = "0";
                    break;
            }

            using (var company = Seeded())
            {
                company.Execute(write);

                Assert.That(company.Rows(read), Is.EqualTo(new[] { expected }));
            }
        }

        [TestCase("schema_info")]
        [TestCase("company_profile")]
        [Description("US2-AC26")]
        public void IdentityRecord_Second_IsRejected(string table)
        {
            var sql = table == "schema_info"
                ? "INSERT INTO schema_info (version, company_id) VALUES (3, '9d8c7b6a-5f4e-4d3c-8b2a-190807060504')"
                : "INSERT INTO company_profile (company_id, code, display_name, first_posting_date) "
                    + "VALUES ('9d8c7b6a-5f4e-4d3c-8b2a-190807060504', 'BIRCH', 'Birch Workshop', '2026-01-01')";

            Reject(sql, "23505", "uq_" + table + "_single");
        }

        [TestCase("invoice total", "ck_sales_invoice_total_number")]
        [TestCase("line unit price", "ck_sales_invoice_line_unit_price_snapshot_number")]
        [TestCase("line unit cost", "ck_sales_invoice_line_unit_cost_snapshot_number")]
        [TestCase("line total", "ck_sales_invoice_line_line_total_number")]
        [TestCase("movement unit cost", "ck_stock_movement_unit_cost_number")]
        public void Amount_NotANumber_IsRejected(string amount, string constraint)
        {
            var sql = amount == "invoice total" ? RecordSql.Invoice(total: NotANumber)
                : amount == "line unit price" ? RecordSql.InvoiceLine(unitPrice: NotANumber)
                : amount == "line unit cost" ? RecordSql.InvoiceLine(unitCost: NotANumber)
                : amount == "line total" ? RecordSql.InvoiceLine(lineTotal: NotANumber)
                : RecordSql.StockMovement(unitCost: NotANumber);

            Reject(sql, "23514", constraint);
        }

        private static MigratedDatabase Seeded()
        {
            var company = MigratedDatabase.Company();
            company.SeedPostedSale();
            return company;
        }

        private static void Reject(string sql, string sqlState, string constraint)
        {
            using (var company = Seeded())
            {
                company.RejectedByConstraint(sql, sqlState, constraint);
            }
        }
    }
}
