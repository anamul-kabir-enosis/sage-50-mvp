using System;
using System.Data;
using System.Threading.Tasks;
using Npgsql;
using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class JournalConstraintTests
    {
        private const string NotANumber = "'NaN'::numeric";
        private const string Committed = "(SELECT journal_id FROM journal_entry WHERE source_id = '7a1b2c3d-4e5f-4061-8273-8495a6b7c8d9')";
        private const string NewJournal = "currval(pg_get_serial_sequence('journal_entry', 'journal_id'))";

        [Test]
        [Description("US2-AC6")]
        public void Journal_Unbalanced_IsRejectedAtCommit()
        {
            using (var company = Seeded())
            {
                company.RejectedAtCommit(RecordSql.Journal("25.00", "0.00", "0.00", "20.00"), "23514", "ck_journal_balanced");
            }
        }

        [TestCase("25.00", "25.00", "ck_journal_line_one_side")]
        [TestCase("0.00", "0.00", "ck_journal_line_one_side")]
        [TestCase("-25.00", "0.00", "ck_journal_line_one_side")]
        [TestCase("'NaN'", "'NaN'", "ck_journal_line_amount_number")]
        [Description("US2-AC7")]
        public void JournalLine_NotExactlyOnePositiveSide_IsRejected(string debit, string credit, string constraint)
        {
            using (var company = Seeded())
            {
                company.RejectedByConstraint(RecordSql.JournalLine(debit: debit, credit: credit), "23514", constraint);
            }
        }

        [Test]
        [Description("US2-AC7")]
        public void JournalLine_NotExactlyOnePositiveSide_IsRejected()
        {
            using (var company = Seeded())
            {
                // Each line has one side and the sums compare equal, so only the number check can refuse this journal.
                company.RejectedByConstraint(
                    RecordSql.Journal(NotANumber, "0.00", "0.00", NotANumber),
                    "23514",
                    "ck_journal_line_amount_number");
            }
        }

        [Test]
        [Description("US2-AC19")]
        public void Journal_WithoutLines_IsRejectedAtCommit()
        {
            using (var company = Seeded())
            {
                company.RejectedAtCommit(RecordSql.JournalEntry(), "23514", "ck_journal_balanced");
            }
        }

        [TestCase("removes the credit line")]
        [TestCase("alters the debit")]
        [TestCase("moves the credit line to another journal")]
        [Description("US2-AC20")]
        public void CommittedJournal_LaterLineChange_IsRejected(string change)
        {
            using (var company = Seeded())
            {
                company.Execute(RecordSql.Journal("25.00", "0.00", "0.00", "25.00"));
                if (change == "removes the credit line")
                {
                    company.RejectedByMessage(
                        "DELETE FROM journal_line WHERE credit > 0 AND journal_id = " + Committed,
                        "23001",
                        "ck_journal_line_no_delete");
                    return;
                }

                // The new journal is balanced, so only the one that lost its line can be refused.
                var sql = change == "alters the debit"
                    ? "UPDATE journal_line SET debit = 30.00 WHERE debit > 0 AND journal_id = " + Committed
                    : RecordSql.JournalEntry(sourceId: "8b2c3d4e-5f60-4172-9384-95a6b7c8d9e0")
                        + "; UPDATE journal_line SET journal_id = " + NewJournal + " WHERE credit > 0 AND journal_id = " + Committed
                        + "; " + RecordSql.JournalLine(journalId: NewJournal);

                company.RejectedAtCommit(sql, "23514", "ck_journal_balanced");
            }
        }

        [Test]
        public void Journal_ConcurrentLineMoves_SecondWriterIsRejected()
        {
            using (var company = Seeded())
            {
                // Two balanced pairs, so either one can leave and the journal still balances for the writer that moves it.
                company.Execute(RecordSql.Journal("25.00", "0.00", "0.00", "25.00")
                    + "; " + RecordSql.JournalLine(journalId: Committed, debit: "10.00")
                    + "; " + RecordSql.JournalLine(journalId: Committed, debit: "0.00", credit: "10.00"));
                var writerA = company.Open();
                var writerB = company.Open();

                using (var transactionB = writerB.BeginTransaction(IsolationLevel.ReadCommitted))
                using (var transactionA = writerA.BeginTransaction(IsolationLevel.ReadCommitted))
                using (var checkA = new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE", writerA, transactionA))
                using (var checkB = new NpgsqlCommand("SET CONSTRAINTS ALL IMMEDIATE", writerB, transactionB))
                {
                    MoveLines(writerA, transactionA, "8b2c3d4e-5f60-4172-9384-95a6b7c8d9e0", "25.00");
                    MoveLines(writerB, transactionB, "9c3d4e5f-6071-4283-a495-a6b7c8d9e0f1", "10.00");
                    checkA.ExecuteNonQuery();

                    checkB.CommandTimeout = 30;
                    Task pending = checkB.ExecuteNonQueryAsync();
                    try
                    {
                        Assert.That(Task.WaitAny(new[] { pending }, TimeSpan.FromSeconds(2)), Is.EqualTo(-1), "B did not wait for A");
                        transactionA.Commit();
                    }
                    finally
                    {
                        // A ends first, so B's command is over before B's transaction is disposed.
                        transactionA.Dispose();
                        Task.WaitAny(new[] { pending }, TimeSpan.FromSeconds(40));
                    }

                    var failure = Assert.Throws<PostgresException>(() => pending.GetAwaiter().GetResult());
                    Assert.That(failure.SqlState, Is.EqualTo("23514"), failure.MessageText);
                    Assert.That(failure.MessageText, Does.Contain("ck_journal_balanced"));
                }
            }
        }

        [TestCase("debit")]
        [TestCase("credit")]
        public void JournalLine_NullAmount_IsRejected(string column)
        {
            var sql = column == "debit"
                ? RecordSql.JournalLine(debit: "NULL")
                : RecordSql.JournalLine(credit: "NULL");
            using (var company = Seeded())
            {
                company.RejectedByColumn(sql, "23502", column);
            }
        }

        [Test]
        public void Journal_SecondForOneSource_IsRejected()
        {
            using (var company = Seeded())
            {
                company.RejectedByConstraint(
                    RecordSql.JournalEntry(sourceId: RecordSql.SeedInvoiceId.Trim('\'')),
                    "23505",
                    "uq_journal_entry_source");
            }
        }

        [TestCase("SALES_INVOICE", "1")]
        [TestCase("SALES_INVOICE", "7A1B2C3D-4E5F-4061-8273-8495A6B7C8D9")]
        [TestCase("OPENING_STOCK", "0")]
        [TestCase("OPENING_STOCK", "01")]
        [TestCase("OPENING_STOCK", "P300")]
        public void SourceId_Malformed_IsRejected(string sourceType, string sourceId)
        {
            using (var company = Seeded())
            {
                company.RejectedByConstraint(
                    RecordSql.JournalEntry(sourceType, sourceId),
                    "23514",
                    "ck_journal_entry_source_id_form");
                company.RejectedByConstraint(
                    RecordSql.StockMovement(sourceType: sourceType, sourceId: sourceId),
                    "23514",
                    "ck_stock_movement_source_id_form");
            }
        }

        private static void MoveLines(NpgsqlConnection writer, NpgsqlTransaction transaction, string sourceId, string amount)
        {
            var sql = RecordSql.JournalEntry(sourceId: sourceId)
                + "; UPDATE journal_line SET journal_id = " + NewJournal
                + " WHERE " + amount + " IN (debit, credit) AND journal_id = " + Committed;
            using (var command = new NpgsqlCommand(sql, writer, transaction))
            {
                command.ExecuteNonQuery();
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
