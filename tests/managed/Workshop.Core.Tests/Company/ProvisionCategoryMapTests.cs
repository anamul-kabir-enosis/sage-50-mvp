using System;
using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class ProvisionCategoryMapTests
    {
        private static readonly string[] ActionPhrases =
        {
            "choose another code",
            "correct the field",
            "remove the leftover database outside the product",
            "try again later",
        };

        [Test]
        [Description("FR-014 mapping: code, name or date rule fails")]
        public void Map_CodeRuleFailure_IsInvalidInput()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.CodeRule), Is.EqualTo(ProvisionCategory.InvalidInput));
        }

        [Test]
        [Description("FR-014 mapping: code held by a reserved, provisioning or ready row")]
        public void Map_CodeHeldByRow_IsCodeInUse()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.CodeHeldByRow), Is.EqualTo(ProvisionCategory.CodeInUse));
        }

        [Test]
        [Description("FR-014 mapping: database creation refused")]
        public void Map_CreateRefused_IsDatabaseCreationFailed()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.CreateRefused), Is.EqualTo(ProvisionCategory.DatabaseCreationFailed));
        }

        [Test]
        [Description("FR-014 mapping: migration fails")]
        public void Map_MigrationFailure_IsMigrationFailed()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.MigrationFailure), Is.EqualTo(ProvisionCategory.MigrationFailed));
        }

        [Test]
        [Description("FR-019: a retry refused by a leftover or an unknown database state is database creation failed")]
        public void Map_RetryRefusedByLeftover_IsDatabaseCreationFailed()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.RetryRefusedByLeftover), Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: leftover retry refusal category");
        }

        [Test]
        [Description("FR-014 mapping: validation fails")]
        public void Map_ValidationFailure_IsValidationFailed()
        {
            Assert.That(ProvisionCategoryMap.For(ProvisionFailure.ValidationFailure), Is.EqualTo(ProvisionCategory.ValidationFailed));
        }

        [Test]
        [Description("FR-014 and FR-021: a refused failed mark is database creation failed and names the catalog")]
        public void Map_MarkFailedRefused_IsDatabaseCreationFailedNamingCatalog()
        {
            ProvisionCategory category = ProvisionCategoryMap.ForMarkFailedRefused(ProvisionCategory.MigrationFailed);

            Assert.That(category, Is.EqualTo(ProvisionCategory.DatabaseCreationFailed), "RED: refused failed mark category");
            Assert.That(ProvisionCategoryMap.MarkFailedRefusedMessage(category, "wsa_catalog_wsa08"), Does.Contain("'wsa_catalog_wsa08'"));
        }

        [Test]
        [Description("FR-014: each message names the quoted record and one action phrase")]
        public void Message_EachCategory_NamesQuotedFieldAndOneActionPhrase()
        {
            foreach (ProvisionCategory category in Enum.GetValues(typeof(ProvisionCategory)))
            {
                string message = ProvisionCategoryMap.Message(category, "ALDER");

                Assert.That(message, Does.Contain("'ALDER'"), "RED: quoted name missing for " + category);

                int phrases = 0;
                foreach (string phrase in ActionPhrases)
                {
                    if (message.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        phrases++;
                    }
                }

                Assert.That(phrases, Is.EqualTo(1), "RED: expected exactly one action phrase for " + category + ": " + message);
            }
        }

        [Test]
        [Description("US2-AC10: a leftover names the database in quotes and advises removal outside the product")]
        public void Message_Leftover_NamesDatabaseAndRemoveAction()
        {
            string message = ProvisionCategoryMap.LeftoverMessage("wsa_c_0123456789abcdef0123456789abcdef");

            Assert.That(message, Does.Contain("'wsa_c_0123456789abcdef0123456789abcdef'"));
            Assert.That(message, Does.Contain("remove the leftover database outside the product"));
        }
    }
}
