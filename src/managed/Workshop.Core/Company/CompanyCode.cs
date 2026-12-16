namespace Workshop.Core.Company
{
    public static class CompanyCode
    {
        private const int MinLength = 3;
        private const int MaxLength = 16;

        /// <summary>FR-001: trims spaces and tabs, upper-cases ASCII letters, checks 3-16 characters and the character rules.</summary>
        public static FieldCheck<string> Validate(string raw)
        {
            if (raw == null)
            {
                return Refuse("Code is missing");
            }

            string trimmed = raw.Trim(' ', '\t');
            if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
            {
                return Refuse("Code must be 3 to 16 characters");
            }

            var chars = new char[trimmed.Length];
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                bool isLetter = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
                bool isDigit = c >= '0' && c <= '9';

                if (!isLetter && !isDigit)
                {
                    return Refuse("Code may contain only ASCII letters and digits");
                }

                if (i == 0 && !isLetter)
                {
                    return Refuse("Code must start with a letter");
                }

                chars[i] = isLetter ? char.ToUpperInvariant(c) : c;
            }

            return new FieldCheck<string>(true, new string(chars), null);
        }

        private static FieldCheck<string> Refuse(string reason)
        {
            return new FieldCheck<string>(false, null, reason);
        }
    }
}
