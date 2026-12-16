using System;
using System.Collections.Generic;
using System.Globalization;
using Workshop.Core.Company;

namespace Workshop.Data.Provisioning
{
    /// <summary>The outcome of one company-database step: success, or a category with the failed check.</summary>
    public sealed class CompanyStepOutcome
    {
        private CompanyStepOutcome(bool isSuccess, ProvisionCategory? category, string detail)
        {
            IsSuccess = isSuccess;
            Category = category;
            Detail = detail;
        }

        public bool IsSuccess { get; }

        public ProvisionCategory? Category { get; }

        public string Detail { get; }

        public static CompanyStepOutcome Succeeded()
        {
            return new CompanyStepOutcome(true, null, null);
        }

        public static CompanyStepOutcome Failed(ProvisionCategory category, string detail)
        {
            return new CompanyStepOutcome(false, category, detail);
        }
    }

    /// <summary>Writes the company profile and validates one company database (FR-007, FR-008).</summary>
    public sealed class CompanyProvisioner
    {
        private static readonly RequiredRole[] Roles =
        {
            new RequiredRole("AR", "Accounts Receivable 1100"),
            new RequiredRole("SALES", "Sales 4000"),
            new RequiredRole("INVENTORY", "Inventory 1300"),
            new RequiredRole("COGS", "Cost of Goods Sold 5000"),
            new RequiredRole("OPENING_BALANCE", "Opening Balance 3900"),
        };

        private readonly ICompanyDatabaseReader _reader;
        private readonly ICompanyDatabaseWriter _writer;

        public CompanyProvisioner(ICompanyDatabaseReader reader, ICompanyDatabaseWriter writer)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        }

        public CompanyStepOutcome WriteProfile(Guid companyId, string code, string displayName, DateTime firstPostingDate)
        {
            FieldCheck<string> name = CompanyDisplayName.Validate(displayName);
            if (!name.IsAccepted)
            {
                throw new ArgumentException(name.Reason, nameof(displayName));
            }

            try
            {
                _writer.InsertProfile(companyId, code, name.Value, firstPostingDate);
                return CompanyStepOutcome.Succeeded();
            }
            catch (Exception failure)
            {
                return CompanyStepOutcome.Failed(ProvisionCategory.MigrationFailed, "profile insert was refused: " + failure.Message);
            }
        }

        public CompanyStepOutcome ValidateCompany(Guid catalogIdentity)
        {
            int? version = _reader.ReadSchemaVersion();
            if (version != ProvisioningSchema.RequiredVersion)
            {
                string found = version.HasValue ? version.Value.ToString(CultureInfo.InvariantCulture) : "absent";
                return Invalid("schema version is " + found + ", required " + ProvisioningSchema.RequiredVersion.ToString(CultureInfo.InvariantCulture));
            }

            var present = new HashSet<string>(_reader.ReadRoleCodes(), StringComparer.Ordinal);
            foreach (RequiredRole role in Roles)
            {
                if (!present.Contains(role.Code))
                {
                    return Invalid("account mapping for " + role.Label + " is missing");
                }
            }

            Guid? identity = _reader.ReadCompanyIdentity();
            if (identity != catalogIdentity)
            {
                return Invalid("company identity does not match the catalog identity");
            }

            return CompanyStepOutcome.Succeeded();
        }

        private static CompanyStepOutcome Invalid(string detail)
        {
            return CompanyStepOutcome.Failed(ProvisionCategory.ValidationFailed, detail);
        }

        private sealed class RequiredRole
        {
            public RequiredRole(string code, string label)
            {
                Code = code;
                Label = label;
            }

            public string Code { get; }

            public string Label { get; }
        }
    }
}
