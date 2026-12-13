using System;
using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class InvoiceConstraintTests
    {
        private const string TooLong = "'ABCDEFGHIJ-ABCDEFGHIJ-ABCDEFGHI'";
        private const string MissingId = "999999";

        [Test]
        [Description("US2-AC8")]
        public void Invoice_SameCustomerAndReference_IsRejected()
        {
            Reject(
                RecordSql.Invoice(reference: "'si-1001'", referenceNorm: "'SI-1001'"),
                "23505",
                "uq_sales_invoice_customer_reference");
        }

        [Test]
        [Description("US2-AC9")]
        public void Invoice_SameReferenceOtherCustomer_IsStored()
        {
            using (var company = Seeded())
            {
                company.Execute(RecordSql.Customer());
                company.Execute(RecordSql.Invoice(
                    reference: "'SI-1001'",
                    referenceNorm: "'SI-1001'",
                    customerId: "(SELECT customer_id FROM customer WHERE code = 'C101')"));

                Assert.That(
                    company.Rows("SELECT count(DISTINCT invoice_id) FROM sales_invoice WHERE reference_norm = 'SI-1001'"),
                    Is.EqualTo(new[] { "2" }));
            }
        }

        [Test]
        [Description("US2-AC10")]
        public void Invoice_ReusedSaveOperation_IsRejected()
        {
            Reject(
                RecordSql.Invoice(saveOperationId: RecordSql.SeedSaveOperationId),
                "23505",
                "uq_sales_invoice_save_operation_id");
        }

        [TestCase("invoice line item", "fk_sales_invoice_line_item")]
        [TestCase("invoice line invoice", "fk_sales_invoice_line_invoice")]
        [TestCase("invoice customer", "fk_sales_invoice_customer")]
        [TestCase("item primary vendor", "fk_item_primary_vendor")]
        [TestCase("journal line account", "fk_journal_line_account")]
        [TestCase("journal line journal", "fk_journal_line_journal")]
        [TestCase("account mapping account", "fk_account_mapping_account")]
        [TestCase("stock movement item", "fk_stock_movement_item")]
        [TestCase("inventory balance item", "fk_inventory_balance_item")]
        [Description("US2-AC11")]
        public void Record_ReferringToMissingRecord_IsRejected(string reference, string constraint)
        {
            string sql;
            switch (reference)
            {
                case "invoice line item":
                    sql = RecordSql.InvoiceLine(itemId: MissingId);
                    break;
                case "invoice line invoice":
                    sql = RecordSql.InvoiceLine(invoiceId: RecordSql.NewInvoiceId);
                    break;
                case "invoice customer":
                    sql = RecordSql.Invoice(customerId: MissingId);
                    break;
                case "item primary vendor":
                    sql = RecordSql.Item(primaryVendorId: MissingId);
                    break;
                case "journal line account":
                    sql = RecordSql.JournalLine(accountId: MissingId);
                    break;
                case "journal line journal":
                    sql = RecordSql.JournalLine(journalId: MissingId);
                    break;
                case "account mapping account":
                    sql = "UPDATE account_mapping SET account_id = " + MissingId + " WHERE role = 'AR'";
                    break;
                case "stock movement item":
                    sql = RecordSql.StockMovement(itemId: MissingId);
                    break;
                default:
                    sql = "INSERT INTO inventory_balance (item_id, qty_on_hand) VALUES (" + MissingId + ", 1)";
                    break;
            }

            Reject(sql, "23503", constraint);
        }

        [TestCase("31-character reference", "ck_sales_invoice_reference_length")]
        [TestCase("31-character normalized reference", "ck_sales_invoice_reference_norm_length")]
        [TestCase("blank reference", "ck_sales_invoice_reference")]
        [TestCase("blank normalized reference", "ck_sales_invoice_reference_norm")]
        [TestCase("blank request fingerprint", "ck_sales_invoice_request_hash")]
        [TestCase("no save operation identity", "save_operation_id")]
        [TestCase("no request fingerprint", "request_hash")]
        [Description("US2-AC12")]
        public void Invoice_DefectiveIdentityValue_IsRejected(string defect, string rule)
        {
            var sql = defect == "31-character reference" ? RecordSql.Invoice(reference: TooLong)
                : defect == "31-character normalized reference" ? RecordSql.Invoice(referenceNorm: TooLong)
                : defect == "blank reference" ? RecordSql.Invoice(reference: "'  '")
                : defect == "blank normalized reference" ? RecordSql.Invoice(referenceNorm: "''")
                : defect == "blank request fingerprint" ? RecordSql.Invoice(requestHash: "' '")
                : defect == "no save operation identity" ? RecordSql.Invoice(saveOperationId: "NULL")
                : RecordSql.Invoice(requestHash: "NULL");

            if (defect.StartsWith("no ", StringComparison.Ordinal))
            {
                using (var company = Seeded())
                {
                    company.RejectedByColumn(sql, "23502", rule);
                }
            }
            else
            {
                Reject(sql, "23514", rule);
            }
        }

        [TestCase("UPDATE customer SET billing_address = '1 New Road'", "SELECT billing_address_snapshot FROM sales_invoice", "18 Meadow Way")]
        [TestCase("UPDATE customer SET terms_days = 15", "SELECT terms_days_snapshot FROM sales_invoice", "30")]
        [TestCase("UPDATE item SET description = 'Card Board'", "SELECT description_snapshot FROM sales_invoice_line", "Poster Board")]
        [TestCase("UPDATE item SET selling_price = 18.00", "SELECT unit_price_snapshot FROM sales_invoice_line", "12.50")]
        [TestCase("UPDATE item SET standard_cost = 6.00", "SELECT unit_cost_snapshot FROM sales_invoice_line", "5.00")]
        [Description("US2-AC13")]
        public void InvoiceSnapshot_LaterMasterChange_IsUnchanged(string change, string snapshot, string expected)
        {
            using (var company = Seeded())
            {
                Assert.That(company.Execute(change), Is.EqualTo(1));

                Assert.That(company.Rows(snapshot), Is.EqualTo(new[] { expected }));
            }
        }

        [TestCase("0")]
        [TestCase("-1")]
        [Description("US2-AC16")]
        public void InvoiceLine_QuantityNotPositive_IsRejected(string quantity)
        {
            Reject(RecordSql.InvoiceLine(quantity: quantity), "23514", "ck_sales_invoice_line_quantity");
        }

        [Test]
        public void InvoiceLine_DuplicateLineNumber_IsRejected()
        {
            Reject(RecordSql.InvoiceLine(lineNo: "1"), "23505", "uq_sales_invoice_line_line_no");
        }

        [Test]
        public void InvoiceLine_NumberNotPositive_IsRejected()
        {
            Reject(RecordSql.InvoiceLine(lineNo: "0"), "23514", "ck_sales_invoice_line_line_no");
        }

        [TestCase("-1")]
        [TestCase("366")]
        public void Invoice_TermsOutsideRange_IsRejected(string days)
        {
            Reject(RecordSql.Invoice(termsDays: days), "23514", "ck_sales_invoice_terms_days");
        }

        [Test]
        [Description("US2-AC21")]
        public void InvoiceKey_Change_IsRejected()
        {
            using (var company = Seeded())
            {
                // No lines, so the line foreign key cannot cause the rejection.
                company.Execute(RecordSql.Invoice());

                company.RejectedByMessage(
                    "UPDATE sales_invoice SET invoice_id = '8b2c3d4e-5f60-4172-9384-95a6b7c8d9e0' WHERE invoice_id = " + RecordSql.NewInvoiceId,
                    "23514",
                    "ck_sales_invoice_key_fixed");
            }
        }

        [Test]
        [Description("US2-AC24")]
        public void InvoiceDates_OtherSessionTimeZone_AreUnchanged()
        {
            const string read =
                "SELECT posting_date::text || ' ' || due_date::text || ' ' || extract(epoch FROM created_at)::text FROM sales_invoice";
            using (var company = Seeded())
            {
                company.Execute("SET TIME ZONE 'UTC'");
                var before = company.Rows(read);
                company.Execute("SET TIME ZONE 'Pacific/Kiritimati'");

                Assert.That(company.Rows(read), Is.EqualTo(before));
                Assert.That(before[0], Does.StartWith("2026-03-05 2026-04-04 "));
            }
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
