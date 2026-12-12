using System;
using System.Collections.Generic;
using System.Globalization;
using Npgsql;

namespace Workshop.Data.Connections
{
    public sealed class SelfTestResult
    {
        public bool IsMatch { get; set; }

        public string Report { get; set; }

        public ProofRow NpgsqlRow { get; set; }

        public ProofRow AdoRow { get; set; }
    }

    /// <summary>
    /// Compares the proof row read through Npgsql with the one read through native ADO and with the expected row
    /// (both paths agree after a change in the database, so agreement alone is not enough).
    /// </summary>
    public static class DiagnosticsSelfTest
    {
        private const string Prefix = "WSA-PROOF";
        private const string DateForm = "yyyy-MM-dd";
        private static readonly string[] FieldNames = { "id", "label", "amount", "created" };

        public static SelfTestResult Run(ConnectionSettings settings, Func<string> nativeCanonicalLine)
        {
            return Run(settings, nativeCanonicalLine, PackagePins.LoadedVersion);
        }

        /// <summary>
        /// Checks the pinned packages with <paramref name="loaded"/>, then runs the proof. A difference throws
        /// <see cref="PackagePinException"/> before any connection opens.
        /// </summary>
        public static SelfTestResult Run(ConnectionSettings settings, Func<string> nativeCanonicalLine, Func<string, Version> loaded)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (nativeCanonicalLine == null)
            {
                throw new ArgumentNullException(nameof(nativeCanonicalLine));
            }

            PackagePins.Verify(loaded);
            var npgsqlRow = ReadRow(settings);
            return Compare(npgsqlRow, nativeCanonicalLine());
        }

        /// <summary>Compares the Npgsql row and the native canonical line with the expected proof row.</summary>
        public static SelfTestResult Compare(ProofRow npgsqlRow, string adoCanonicalLine)
        {
            if (npgsqlRow == null)
            {
                throw new ArgumentNullException(nameof(npgsqlRow));
            }

            var adoRow = Parse(adoCanonicalLine);
            var expected = Fields(new ProofRow { Id = 1, Label = "ALDER", Amount = 12.50m, Created = new DateTime(2026, 1, 1) });
            var npgsql = Fields(npgsqlRow);
            var ado = Fields(adoRow);

            var differences = new List<string>();
            for (var i = 0; i < FieldNames.Length; i++)
            {
                if (!string.Equals(expected[i], npgsql[i], StringComparison.Ordinal) || !string.Equals(expected[i], ado[i], StringComparison.Ordinal))
                {
                    differences.Add("MISMATCH field=" + FieldNames[i] + " expected=" + expected[i] + " npgsql=" + npgsql[i] + " ado=" + ado[i]);
                }
            }

            return new SelfTestResult
            {
                IsMatch = differences.Count == 0,
                Report = differences.Count == 0 ? "MATCH" : string.Join(Environment.NewLine, differences),
                NpgsqlRow = npgsqlRow,
                AdoRow = adoRow
            };
        }

        public static string Render(SelfTestResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            return result.Report;
        }

        private static ProofRow ReadRow(ConnectionSettings settings)
        {
            using (var connection = NpgsqlConnectionFactory.Open(settings, DatabaseName.Create("wsa_proof")))
            using (var command = new NpgsqlCommand("select id, label, amount, created from public.proof_row where id = @id", connection))
            {
                command.Parameters.AddWithValue("id", 1);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new InvalidOperationException("The proof row is missing from wsa_proof. Run db/proof/Initialize-ProofDb.ps1.");
                    }

                    return new ProofRow
                    {
                        Id = reader.GetInt32(0),
                        Label = reader.GetString(1),
                        Amount = reader.GetDecimal(2),
                        Created = reader.GetDateTime(3).Date
                    };
                }
            }
        }

        private static ProofRow Parse(string line)
        {
            var parts = (line ?? string.Empty).Split('|');
            if (parts.Length != 5 || parts[0] != Prefix)
            {
                throw new FormatException("The native proof row line is not of the form " + Prefix + "|id|label|amount|created: " + line);
            }

            return new ProofRow
            {
                Id = int.Parse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture),
                Label = parts[2],
                Amount = decimal.Parse(parts[3], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture),
                Created = DateTime.ParseExact(parts[4], DateForm, CultureInfo.InvariantCulture)
            };
        }

        // The amount keeps its own scale here, so 12.5 differs from 12.50.
        private static string[] Fields(ProofRow row)
        {
            return new[]
            {
                row.Id.ToString(CultureInfo.InvariantCulture),
                row.Label,
                row.Amount.ToString(CultureInfo.InvariantCulture),
                row.Created.ToString(DateForm, CultureInfo.InvariantCulture)
            };
        }
    }
}
