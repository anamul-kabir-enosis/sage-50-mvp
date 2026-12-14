namespace Workshop.Data.Tests.Migrations.Support
{
    /// <summary>Valid writes in which a rejection test changes one thing. Every argument is a constant of a test.</summary>
    internal static class RecordSql
    {
        public const string SeedInvoiceId = "'0f1e2d3c-4b5a-4978-8695-a4b3c2d1e0f1'";
        public const string SeedSaveOperationId = "'1a2b3c4d-5e6f-4a1b-9c2d-3e4f5a6b7c8d'";
        public const string NewInvoiceId = "'7a1b2c3d-4e5f-4061-8273-8495a6b7c8d9'";
        public const string SeedItemId = "(SELECT item_id FROM item WHERE code = 'P300')";

        public static string Customer(string code = "C101", string name = "Other", string billingAddress = "'1 Any Street'", string termsDays = "30")
        {
            return "INSERT INTO customer (code, name, billing_address, terms_days) VALUES ('" + code + "', '" + name + "', "
                + billingAddress + ", " + termsDays + ")";
        }

        public static string Vendor(string code = "V201", string termsDays = "15")
        {
            return "INSERT INTO vendor (code, name, terms_days) VALUES ('" + code + "', 'Other', " + termsDays + ")";
        }

        public static string Item(string code = "P301", string sellingPrice = "1.00", string standardCost = "1.00", string primaryVendorId = "NULL")
        {
            return "INSERT INTO item (code, description, primary_vendor_id, selling_price, standard_cost) VALUES ('" + code
                + "', 'Other', " + primaryVendorId + ", " + sellingPrice + ", " + standardCost + ")";
        }

        public static string Account(string code = "1101", string type = "asset", string normalSide = "debit")
        {
            return "INSERT INTO account (account_code, name, account_type, normal_side) VALUES ('" + code + "', 'Other', '"
                + type + "', '" + normalSide + "')";
        }

        public static string Company(
            string code = "ALDER",
            string companyId = "c3f6c619-76c0-4ce8-ab6c-80052b2fdd22",
            string databaseName = "wsa_test_alder",
            string status = "ready",
            string provisioningOperationId = "NULL")
        {
            return "INSERT INTO company (company_id, code, display_name, database_name, status, first_posting_date, provisioning_operation_id) VALUES ('"
                + companyId + "', '" + code + "', 'Alder Workshop', '" + databaseName + "', '" + status + "', '2026-01-01', "
                + provisioningOperationId + ")";
        }

        public static string Invoice(
            string invoiceId = NewInvoiceId,
            string reference = "'SI-1002'",
            string referenceNorm = "'SI-1002'",
            string customerId = "(SELECT customer_id FROM customer WHERE code = 'C100')",
            string termsDays = "30",
            string total = "12.50",
            string status = "'POSTED'",
            string saveOperationId = "'2b3c4d5e-6f70-4b2c-8d3e-4f5a6b7c8d9e'",
            string requestHash = "'test-hash'")
        {
            return "INSERT INTO sales_invoice (invoice_id, reference, reference_norm, customer_id, posting_date, due_date, "
                + "terms_days_snapshot, billing_address_snapshot, total, status, save_operation_id, request_hash) VALUES ("
                + invoiceId + ", " + reference + ", " + referenceNorm + ", " + customerId + ", '2026-03-06', '2026-04-05', "
                + termsDays + ", '18 Meadow Way', " + total + ", " + status + ", " + saveOperationId + ", " + requestHash + ")";
        }

        public static string InvoiceLine(
            string invoiceId = SeedInvoiceId,
            string lineNo = "2",
            string itemId = SeedItemId,
            string quantity = "1",
            string unitPrice = "12.50",
            string unitCost = "5.00",
            string lineTotal = "12.50")
        {
            return "INSERT INTO sales_invoice_line (invoice_id, line_no, item_id, description_snapshot, quantity, "
                + "unit_price_snapshot, unit_cost_snapshot, line_total) VALUES (" + invoiceId + ", " + lineNo + ", " + itemId
                + ", 'Poster Board', " + quantity + ", " + unitPrice + ", " + unitCost + ", " + lineTotal + ")";
        }

        public static string StockMovement(
            string itemId = SeedItemId,
            string movementType = "SALE",
            string unitCost = "5.00",
            string sourceType = "SALES_INVOICE",
            string sourceId = "7a1b2c3d-4e5f-4061-8273-8495a6b7c8d9")
        {
            return "INSERT INTO stock_movement (item_id, movement_type, qty_delta, unit_cost, source_type, source_id) VALUES ("
                + itemId + ", '" + movementType + "', -1, " + unitCost + ", '" + sourceType + "', '" + sourceId + "')";
        }

        public static string JournalEntry(string sourceType = "SALES_INVOICE", string sourceId = "7a1b2c3d-4e5f-4061-8273-8495a6b7c8d9")
        {
            return "INSERT INTO journal_entry (entry_date, source_type, source_id) VALUES ('2026-03-06', '" + sourceType + "', '" + sourceId + "')";
        }

        /// <summary>A new journal with a line on 1100 and a line on 4000, in one statement.</summary>
        public static string Journal(string firstDebit, string firstCredit, string secondDebit, string secondCredit)
        {
            return "WITH j AS (" + JournalEntry() + " RETURNING journal_id) "
                + "INSERT INTO journal_line (journal_id, account_id, debit, credit) "
                + "SELECT j.journal_id, a.account_id, v.debit, v.credit FROM j CROSS JOIN (VALUES ('1100', "
                + firstDebit + ", " + firstCredit + "), ('4000', " + secondDebit + ", " + secondCredit + ")) "
                + "AS v (code, debit, credit) JOIN account a ON a.account_code = v.code";
        }

        public static string JournalLine(
            string journalId = "(SELECT journal_id FROM journal_entry WHERE source_type = 'SALES_INVOICE')",
            string accountId = "(SELECT account_id FROM account WHERE account_code = '1100')",
            string debit = "25.00",
            string credit = "0.00")
        {
            return "INSERT INTO journal_line (journal_id, account_id, debit, credit) VALUES (" + journalId + ", " + accountId
                + ", " + debit + ", " + credit + ")";
        }
    }
}
