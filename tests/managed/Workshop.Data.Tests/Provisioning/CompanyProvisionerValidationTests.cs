using System;
using System.Collections.Generic;
using NUnit.Framework;
using Workshop.Core.Company;
using Workshop.Data.Provisioning;
using Workshop.Data.Tests.Provisioning.Fakes;

namespace Workshop.Data.Tests.Provisioning
{
    [TestFixture]
    [Category("Unit")]
    public class CompanyProvisionerValidationTests
    {
        private static readonly Guid CompanyId = new Guid("c3f6c619-76c0-4ce8-ab6c-80052b2fdd22");
        private static readonly Guid OtherId = new Guid("9d8c7b6a-5f4e-4d3c-8b2a-190807060504");

        private static readonly List<string> AllRoles = new List<string> { "AR", "SALES", "INVENTORY", "COGS", "OPENING_BALANCE" };

        [Test]
        [Description("PO-15, FR-008: matching version, five role codes and identity pass")]
        public void Validate_MatchingVersionRolesAndIdentity_Passes()
        {
            CompanyStepOutcome outcome = Validate(Matching());

            Assert.That(outcome.IsSuccess, Is.True, "RED: " + outcome.Detail);
        }

        [Test]
        [Description("US2-AC7: schema version other than 2 is validation failed, naming the version")]
        public void Validate_SchemaVersionOne_IsValidationFailedNamingVersion()
        {
            FakeCompanyDatabaseReader reader = Matching();
            reader.SchemaVersion = 1;

            CompanyStepOutcome outcome = Validate(reader);

            Assert.That(outcome.IsSuccess, Is.False, "RED: version mismatch passed");
            Assert.That(outcome.Category, Is.EqualTo(ProvisionCategory.ValidationFailed), "RED: category");
            Assert.That(outcome.Detail, Does.Contain("version"), "RED: detail names the version");
        }

        [Test]
        [Description("US2-AC8: a missing account mapping is validation failed, naming the account")]
        public void Validate_MissingAccountMapping_IsValidationFailedNamingAccount()
        {
            FakeCompanyDatabaseReader reader = Matching();
            reader.RoleCodes = new List<string> { "SALES", "INVENTORY", "COGS", "OPENING_BALANCE" };

            CompanyStepOutcome outcome = Validate(reader);

            Assert.That(outcome.IsSuccess, Is.False, "RED: missing mapping passed");
            Assert.That(outcome.Category, Is.EqualTo(ProvisionCategory.ValidationFailed), "RED: category");
            Assert.That(outcome.Detail, Does.Contain("Accounts Receivable 1100"), "RED: detail names the account");
        }

        [Test]
        [Description("US2-AC9: company identity differing from the catalog is validation failed, naming the identity")]
        public void Validate_IdentityDiffersFromCatalog_IsValidationFailedNamingIdentity()
        {
            FakeCompanyDatabaseReader reader = Matching();
            reader.CompanyIdentity = OtherId;

            CompanyStepOutcome outcome = Validate(reader);

            Assert.That(outcome.IsSuccess, Is.False, "RED: identity mismatch passed");
            Assert.That(outcome.Category, Is.EqualTo(ProvisionCategory.ValidationFailed), "RED: category");
            Assert.That(outcome.Detail, Does.Contain("identity"), "RED: detail names the identity");
        }

        private static FakeCompanyDatabaseReader Matching()
        {
            return new FakeCompanyDatabaseReader
            {
                SchemaVersion = ProvisioningSchema.RequiredVersion,
                RoleCodes = new List<string>(AllRoles),
                CompanyIdentity = CompanyId,
            };
        }

        private static CompanyStepOutcome Validate(FakeCompanyDatabaseReader reader)
        {
            var provisioner = new CompanyProvisioner(reader, new FakeCompanyDatabaseWriter());
            return provisioner.ValidateCompany(CompanyId);
        }
    }
}
