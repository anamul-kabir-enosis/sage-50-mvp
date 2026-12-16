using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Workshop.Core.Company
{
    public static class FirstPostingDate
    {
        private static readonly Regex IsoForm = new Regex("^[0-9]{4}-[0-9]{2}-[0-9]{2}$", RegexOptions.CultureInvariant);

        /// <summary>FR-020: parses a real ISO yyyy-MM-dd calendar date (year 0 refused) as a date without time zone.</summary>
        public static FieldCheck<DateTime> Parse(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return Refuse("First posting date is missing");
            }

            if (!IsoForm.IsMatch(raw))
            {
                return Refuse("First posting date must be in the form yyyy-MM-dd");
            }

            DateTime value;
            if (!DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                return Refuse("First posting date is not a real calendar date");
            }

            return new FieldCheck<DateTime>(true, DateTime.SpecifyKind(value, DateTimeKind.Unspecified), null);
        }

        private static FieldCheck<DateTime> Refuse(string reason)
        {
            return new FieldCheck<DateTime>(false, default(DateTime), reason);
        }
    }
}
