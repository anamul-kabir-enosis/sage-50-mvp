using System.Globalization;

namespace Workshop.Core.Company
{
    public static class CompanyDisplayName
    {
        private const int MaxCodePoints = 60;

        /// <summary>FR-002: trims spaces and tabs, refuses blank names, more than 60 code points, or non-printable characters.</summary>
        public static FieldCheck<string> Validate(string raw)
        {
            if (raw == null)
            {
                return Refuse("Display name is missing");
            }

            string trimmed = raw.Trim(' ', '\t');
            if (trimmed.Length == 0)
            {
                return Refuse("Display name is blank");
            }

            int codePoints = 0;
            for (int i = 0; i < trimmed.Length; i += char.IsSurrogatePair(trimmed, i) ? 2 : 1)
            {
                codePoints++;
                if (!IsPrintable(CharUnicodeInfo.GetUnicodeCategory(trimmed, i)))
                {
                    return Refuse("Display name contains a non-printable character");
                }
            }

            if (codePoints > MaxCodePoints)
            {
                return Refuse("Display name is longer than 60 characters");
            }

            return new FieldCheck<string>(true, trimmed, null);
        }

        private static bool IsPrintable(UnicodeCategory category)
        {
            switch (category)
            {
                case UnicodeCategory.Control:
                case UnicodeCategory.Format:
                case UnicodeCategory.Surrogate:
                case UnicodeCategory.PrivateUse:
                case UnicodeCategory.OtherNotAssigned:
                case UnicodeCategory.LineSeparator:
                case UnicodeCategory.ParagraphSeparator:
                    return false;
                default:
                    return true;
            }
        }

        private static FieldCheck<string> Refuse(string reason)
        {
            return new FieldCheck<string>(false, null, reason);
        }
    }
}
