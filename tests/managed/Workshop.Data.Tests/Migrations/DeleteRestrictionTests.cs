using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class DeleteRestrictionTests
    {
        [TestCase("customer C100", "DELETE FROM customer WHERE code = 'C100'", "fk_sales_invoice_customer")]
        [TestCase("vendor V200", "DELETE FROM vendor WHERE code = 'V200'", "fk_item_primary_vendor")]
        [TestCase("item P300", "DELETE FROM item WHERE code = 'P300'", "fk_inventory_balance_item,fk_stock_movement_item,fk_sales_invoice_line_item")]
        [TestCase("account 4000", "DELETE FROM account WHERE account_code = '4000'", "fk_account_mapping_account,fk_journal_line_account")]
        [TestCase("role mapping AR", "DELETE FROM account_mapping WHERE role = 'AR'", "ck_account_mapping_no_delete")]
        [TestCase("invoice", "DELETE FROM sales_invoice", "ck_sales_invoice_no_delete")]
        [TestCase("invoice line", "DELETE FROM sales_invoice_line", "ck_sales_invoice_line_no_delete")]
        [TestCase("stock movement", "DELETE FROM stock_movement WHERE source_type = 'SALES_INVOICE'", "ck_stock_movement_no_delete")]
        [TestCase("journal entry", "DELETE FROM journal_entry WHERE source_type = 'SALES_INVOICE'", "ck_journal_entry_no_delete")]
        [TestCase("journal line", "DELETE FROM journal_line WHERE credit = 25.00", "ck_journal_line_no_delete")]
        [Description("US2-AC23")]
        public void Delete_ReferencedOrPostedRecord_IsRejected(string record, string sql, string rules)
        {
            using (var company = MigratedDatabase.Company())
            {
                company.SeedPostedSale();

                if (rules.StartsWith("ck_"))
                {
                    company.RejectedByMessage(sql, "23001", rules);
                }
                else
                {
                    company.RejectedByAnyConstraint(sql, "23503", rules.Split(','));
                }
            }
        }
    }
}
