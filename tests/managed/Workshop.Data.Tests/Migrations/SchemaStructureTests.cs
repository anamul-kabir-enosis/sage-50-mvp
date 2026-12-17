using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Workshop.Data.Tests.Migrations.Support;
using Workshop.Data.Tests.Proof;

namespace Workshop.Data.Tests.Migrations
{
    [TestFixture]
    [Category("Integration")]
    public class SchemaStructureTests
    {
        private const string Columns =
            "SELECT c.relname || '.' || a.attname || ' ' || format_type(a.atttypid, a.atttypmod) "
            + "|| CASE WHEN a.attnotnull THEN '' ELSE ' null' END "
            + "|| CASE WHEN a.attidentity = 'a' THEN ' identity' ELSE '' END "
            + "|| COALESCE(' default ' || pg_get_expr(d.adbin, d.adrelid), '') "
            + "FROM pg_class c JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped "
            + "LEFT JOIN pg_attrdef d ON d.adrelid = c.oid AND d.adnum = a.attnum "
            + "WHERE c.relnamespace = 'public'::regnamespace AND c.relkind = 'r'";

        private const string PrimaryKeys =
            "SELECT conname || ' ' || conrelid::regclass::text || ' ' || pg_get_constraintdef(oid) "
            + "FROM pg_constraint WHERE connamespace = 'public'::regnamespace AND contype = 'p'";

        private const string History = @"
schema_migrations.version integer
schema_migrations.checksum text
schema_migrations.applied_at timestamp with time zone default now()";

        private const string CatalogColumns = @"
company.company_id uuid
company.code character varying(16)
company.display_name text
company.database_name text
company.status text
company.first_posting_date date
company.schema_version integer null
company.provisioning_operation_id uuid null
company.created_at timestamp with time zone default now()
company.updated_at timestamp with time zone default now()" + History;

        private const string CompanyColumns = @"
schema_info.version integer
schema_info.company_id uuid
company_profile.company_id uuid
company_profile.code character varying(16)
company_profile.display_name text
company_profile.first_posting_date date
company_profile.currency character(3) default 'USD'::bpchar
company_creator_record.company_id uuid
company_creator_record.operation_id uuid
company_creator_record.database_name text
account.account_id bigint identity
account.account_code text
account.name text
account.account_type text
account.normal_side text
account.is_system boolean default false
account_mapping.role text
account_mapping.account_id bigint
customer.customer_id bigint identity
customer.code text
customer.name text
customer.email text null
customer.billing_address text
customer.terms_days integer
customer.is_active boolean default true
customer.row_version integer default 1
vendor.vendor_id bigint identity
vendor.code text
vendor.name text
vendor.email text null
vendor.address text null
vendor.terms_days integer
vendor.is_active boolean default true
vendor.row_version integer default 1
item.item_id bigint identity
item.code text
item.description text
item.primary_vendor_id bigint null
item.selling_price numeric
item.standard_cost numeric
item.is_active boolean default true
item.row_version integer default 1
inventory_balance.item_id bigint
inventory_balance.qty_on_hand integer
inventory_balance.row_version integer default 1
stock_movement.movement_id bigint identity
stock_movement.item_id bigint
stock_movement.movement_type text
stock_movement.qty_delta integer
stock_movement.unit_cost numeric(12,2)
stock_movement.source_type text
stock_movement.source_id text
stock_movement.posted_at timestamp with time zone default now()
journal_entry.journal_id bigint identity
journal_entry.entry_date date
journal_entry.source_type text
journal_entry.source_id text
journal_entry.memo text null
journal_line.line_id bigint identity
journal_line.journal_id bigint
journal_line.account_id bigint
journal_line.debit numeric(12,2) default 0
journal_line.credit numeric(12,2) default 0
sales_invoice.invoice_id uuid
sales_invoice.reference text
sales_invoice.reference_norm text
sales_invoice.customer_id bigint
sales_invoice.posting_date date
sales_invoice.due_date date
sales_invoice.terms_days_snapshot integer
sales_invoice.billing_address_snapshot text
sales_invoice.total numeric(12,2)
sales_invoice.status text default 'POSTED'::text
sales_invoice.save_operation_id uuid
sales_invoice.request_hash text
sales_invoice.created_at timestamp with time zone default now()
sales_invoice_line.line_id bigint identity
sales_invoice_line.invoice_id uuid
sales_invoice_line.line_no integer
sales_invoice_line.item_id bigint
sales_invoice_line.description_snapshot text
sales_invoice_line.quantity integer
sales_invoice_line.unit_price_snapshot numeric(12,2)
sales_invoice_line.unit_cost_snapshot numeric(12,2)
sales_invoice_line.line_total numeric(12,2)" + History;

        [Test]
        [Description("US1-AC8")]
        public void CompanySchema_Migrated_HasBothInvoiceListIndexes()
        {
            using (var company = MigratedDatabase.Company())
            {
                Assert.That(
                    company.Rows("SELECT indexdef FROM pg_indexes WHERE schemaname = 'public' AND indexname IN ('ix_sales_invoice_list', 'ix_sales_invoice_customer') ORDER BY indexname"),
                    Is.EqualTo(new[]
                    {
                        "CREATE INDEX ix_sales_invoice_customer ON public.sales_invoice USING btree (customer_id)",
                        "CREATE INDEX ix_sales_invoice_list ON public.sales_invoice USING btree (posting_date DESC, reference_norm, invoice_id)"
                    }));
            }
        }

        [Test]
        [Description("US1-AC10")]
        public void StarterAccounts_Migrated_CarryNormalSideAndSystemFlag()
        {
            using (var company = MigratedDatabase.Company())
            {
                WriteEvidence("starter-chart.txt", () => string.Join(
                    Environment.NewLine,
                    new[] { "role | code | name | type | normal side | system" }.Concat(company.Rows(
                        "SELECT m.role || ' | ' || a.account_code || ' | ' || a.name || ' | ' || a.account_type || ' | ' || a.normal_side || ' | ' || a.is_system::text "
                        + "FROM account a JOIN account_mapping m USING (account_id) ORDER BY a.account_code"))));

                Assert.That(
                    company.Rows("SELECT account_code || '|' || normal_side || '|' || is_system::text FROM account ORDER BY account_code"),
                    Is.EqualTo(new[] { "1100|debit|true", "1300|debit|true", "3900|credit|true", "4000|credit|true", "5000|debit|true" }));
            }
        }

        [Test]
        [Description("US1-AC12")]
        public void Schema_Migrated_HoldsEveryListedRecordTypeAndField()
        {
            using (var catalog = MigratedDatabase.Catalog())
            using (var company = MigratedDatabase.Company())
            {
                WriteEvidence("schema-catalog.txt", () => Describe(catalog));
                WriteEvidence("schema-company.txt", () => Describe(company));

                Assert.That(catalog.Rows(Columns), Is.EquivalentTo(Lines(CatalogColumns)));
                Assert.That(company.Rows(Columns), Is.EquivalentTo(Lines(CompanyColumns)));
                Assert.That(catalog.Rows(PrimaryKeys), Is.EquivalentTo(new[]
                {
                    "pk_company company PRIMARY KEY (company_id)",
                    "pk_schema_migrations schema_migrations PRIMARY KEY (version)"
                }));
                Assert.That(company.Rows(PrimaryKeys), Is.EquivalentTo(new[]
                {
                    "pk_account account PRIMARY KEY (account_id)",
                    "pk_account_mapping account_mapping PRIMARY KEY (role)",
                    "pk_customer customer PRIMARY KEY (customer_id)",
                    "pk_vendor vendor PRIMARY KEY (vendor_id)",
                    "pk_item item PRIMARY KEY (item_id)",
                    "pk_inventory_balance inventory_balance PRIMARY KEY (item_id)",
                    "pk_stock_movement stock_movement PRIMARY KEY (movement_id)",
                    "pk_journal_entry journal_entry PRIMARY KEY (journal_id)",
                    "pk_journal_line journal_line PRIMARY KEY (line_id)",
                    "pk_sales_invoice sales_invoice PRIMARY KEY (invoice_id)",
                    "pk_sales_invoice_line sales_invoice_line PRIMARY KEY (line_id)",
                    "pk_schema_migrations schema_migrations PRIMARY KEY (version)"
                }));
            }
        }

        private static string[] Lines(string text)
        {
            return text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static void WriteEvidence(string file, Func<string> content)
        {
            var directory = Environment.GetEnvironmentVariable("WSA_EVIDENCE_DIR");
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, file), content() + Environment.NewLine, new UTF8Encoding(false));
            }
        }

        private static string Describe(MigratedDatabase database)
        {
            var settings = ProofEnvironment.Provisioner();
            var start = new ProcessStartInfo("psql", "-X -w -h " + settings.Host + " -p " + settings.Port + " -U " + settings.Role
                + " -d " + database.Name + " -c \"\\d+ public.*\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            // The password travels only in the child's environment, never on its command line or in the output.
            start.EnvironmentVariables["PGPASSWORD"] = settings.Password;
            start.EnvironmentVariables["PGCLIENTENCODING"] = "UTF8";
            using (var process = Process.Start(start))
            {
                var errors = process.StandardError.ReadToEndAsync();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                Assert.That(process.ExitCode, Is.EqualTo(0), errors.Result);
                return output;
            }
        }
    }
}
