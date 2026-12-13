using System;
using System.Globalization;

namespace Workshop.Data.Connections
{
    public sealed class ProofRow
    {
        public int Id { get; set; }

        public string Label { get; set; }

        public decimal Amount { get; set; }

        public DateTime Created { get; set; }

        /// <summary>The text both data paths are compared by: WSA-PROOF|id|label|amount|yyyy-MM-dd.</summary>
        /// <exception cref="InvalidOperationException">The amount does not have exactly two decimals.</exception>
        public string ToCanonical()
        {
            var scale = (decimal.GetBits(Amount)[3] >> 16) & 0xFF;
            if (scale != 2)
            {
                throw new InvalidOperationException("The proof amount must have exactly two decimals, not " + scale + ".");
            }

            return string.Format(CultureInfo.InvariantCulture, "WSA-PROOF|{0}|{1}|{2:0.00}|{3:yyyy-MM-dd}", Id, Label, Amount, Created);
        }
    }
}
