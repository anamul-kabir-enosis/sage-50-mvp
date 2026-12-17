using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class ReferenceDataTests
    {
        private const string OnHand =
            "SELECT i.code || '|' || b.qty_on_hand::text FROM inventory_balance b JOIN item i USING (item_id)";

        private const string OpeningJournals =
            "SELECT count(*) FROM journal_entry WHERE source_type = 'OPENING_STOCK'";

        [Test]
        [Description("US3-AC1")]
        public void ReferenceData_Loaded_HoldsRecordsAndOpeningJournal()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.LoadReferenceData();

                Assert.That(
                    company.Rows("SELECT code || '|' || name || '|' || billing_address || '|' || terms_days::text FROM customer"),
                    Is.EqualTo(new[] { "C100|Finch Studio|18 Meadow Way|30" }));
                Assert.That(
                    company.Rows("SELECT code || '|' || name || '|' || email || '|' || terms_days::text FROM vendor"),
                    Is.EqualTo(new[] { "V200|Kite Supply|orders@kite-supply.example|15" }));
                Assert.That(
                    company.Rows("SELECT i.code || '|' || i.description || '|' || i.selling_price::text || '|' || i.standard_cost::text "
                        + "|| '|' || v.code FROM item i JOIN vendor v ON v.vendor_id = i.primary_vendor_id"),
                    Is.EqualTo(new[] { "P300|Poster Board|12.50|5.00|V200" }));
                Assert.That(company.Rows(OnHand), Is.EqualTo(new[] { "P300|10" }));
                Assert.That(
                    company.Rows("SELECT movement_type || '|' || qty_delta::text || '|' || unit_cost::text || '|' || source_type "
                        + "|| '|' || to_char(posted_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS') FROM stock_movement"),
                    Is.EqualTo(new[] { "OPENING|10|5.00|OPENING_STOCK|2026-01-01 00:00:00" }));
                Assert.That(
                    company.Rows("SELECT to_char(j.entry_date, 'YYYY-MM-DD') || '|' || a.account_code || '|' || l.debit::text || '|' || l.credit::text "
                        + "FROM journal_line l JOIN journal_entry j USING (journal_id) JOIN account a USING (account_id) ORDER BY a.account_code"),
                    Is.EqualTo(new[] { "2026-01-01|1300|50.00|0.00", "2026-01-01|3900|0.00|50.00" }));
                Assert.That(
                    company.Rows("SELECT count(*) FROM journal_entry j JOIN stock_movement s USING (source_type, source_id)"),
                    Is.EqualTo(new[] { "1" }));
                Assert.That(company.Rows(OpeningJournals), Is.EqualTo(new[] { "1" }));
                Assert.That(
                    company.Rows("SELECT version::text || '|' || company_id::text FROM schema_info"),
                    Is.EqualTo(new[] { "3|c3f6c619-76c0-4ce8-ab6c-80052b2fdd22" }));
                Assert.That(
                    company.Rows("SELECT company_id::text || '|' || code || '|' || display_name || '|' "
                        + "|| to_char(first_posting_date, 'YYYY-MM-DD') || '|' || currency FROM company_profile"),
                    Is.EqualTo(new[] { "c3f6c619-76c0-4ce8-ab6c-80052b2fdd22|ALDER|Alder Workshop|2026-01-01|USD" }));
                Assert.That(company.Rows("SELECT count(*) FROM sales_invoice"), Is.EqualTo(new[] { "0" }));
            }
        }

        [Test]
        [Description("US3-AC2")]
        public void TwoCompanies_SameCodes_StayIsolated()
        {
            const string held =
                "SELECT code FROM company_profile UNION ALL SELECT code FROM customer UNION ALL SELECT code FROM vendor "
                + "UNION ALL SELECT code FROM item UNION ALL SELECT reference FROM sales_invoice";

            using (var alder = MigratedDatabase.Company())
            using (var birch = MigratedDatabase.Company())
            {
                alder.LoadReferenceData();
                alder.SeedSale();
                var before = alder.Snapshot();

                birch.SeedPostedSale("BIRCH", "5b1e8a2d-9c47-4f36-b0d5-7a2c6e914f08", "Birch Workshop");

                Assert.That(birch.Rows(held), Is.EqualTo(new[] { "BIRCH", "C100", "V200", "P300", "SI-1001" }));
                Assert.That(alder.Rows(held), Is.EqualTo(new[] { "ALDER", "C100", "V200", "P300", "SI-1001" }));
                Assert.That(alder.Snapshot(), Is.EqualTo(before));
            }
        }

        [Test]
        [Description("US3-AC4")]
        public void ReferenceData_SecondLoad_ChangesNothing()
        {
            using (var company = MigratedDatabase.Company())
            {
                company.LoadReferenceData();

                ReferenceDataIsRejected(company, "uq_schema_info_single");

                Assert.That(company.Rows(OnHand), Is.EqualTo(new[] { "P300|10" }));
                Assert.That(company.Rows(OpeningJournals), Is.EqualTo(new[] { "1" }));
            }
        }

        [Test]
        public void ReferenceData_ConflictingRecordExists_LoadsNothing()
        {
            using (var company = MigratedDatabase.Company())
            {
                // The item comes late in the script, so the identity, customer and vendor are already written.
                company.Execute(RecordSql.Item(code: "P300"));

                ReferenceDataIsRejected(company, "uq_item_code");
            }
        }

        private static void ReferenceDataIsRejected(MigratedDatabase company, string constraint)
        {
            var before = company.Snapshot();

            var failure = Assert.Throws<Npgsql.PostgresException>(company.LoadReferenceData);

            Assert.That(failure.SqlState, Is.EqualTo("23505"), failure.MessageText);
            Assert.That(failure.ConstraintName, Is.EqualTo(constraint));
            Assert.That(company.Snapshot(), Is.EqualTo(before));
        }
    }
}
