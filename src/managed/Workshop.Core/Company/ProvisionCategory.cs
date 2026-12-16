using System;
using System.Globalization;

namespace Workshop.Core.Company
{
    /// <summary>The five FR-014 failure categories.</summary>
    public enum ProvisionCategory
    {
        InvalidInput,
        CodeInUse,
        DatabaseCreationFailed,
        MigrationFailed,
        ValidationFailed,
    }

    /// <summary>The failing step or condition that FR-014 maps to a category.</summary>
    public enum ProvisionFailure
    {
        CodeRule,
        SessionToken,
        CodeHeldByRow,
        CreateRefused,
        NameTakenByForeignDatabase,
        CatalogWriteRefused,
        CreatorRecordRefused,
        FailureAfterCreate,
        MigrationFailure,
        ValidationFailure,
        MarkReadyRefused,
        RetryRefusedByLeftover,
    }

    /// <summary>Maps failures to FR-014 categories and composes the message with one fixed action phrase.</summary>
    public static class ProvisionCategoryMap
    {
        private const string CorrectTheField = "correct the field";
        private const string ChooseAnotherCode = "choose another code";
        private const string TryAgainLater = "try again later";
        private const string RemoveLeftover = "remove the leftover database outside the product";

        public static ProvisionCategory For(ProvisionFailure failure)
        {
            switch (failure)
            {
                case ProvisionFailure.CodeRule:
                case ProvisionFailure.SessionToken:
                    return ProvisionCategory.InvalidInput;
                case ProvisionFailure.CodeHeldByRow:
                    return ProvisionCategory.CodeInUse;
                case ProvisionFailure.CreateRefused:
                case ProvisionFailure.NameTakenByForeignDatabase:
                case ProvisionFailure.CatalogWriteRefused:
                case ProvisionFailure.CreatorRecordRefused:
                case ProvisionFailure.FailureAfterCreate:
                case ProvisionFailure.MarkReadyRefused:
                    return ProvisionCategory.DatabaseCreationFailed;
                case ProvisionFailure.MigrationFailure:
                    return ProvisionCategory.MigrationFailed;
                case ProvisionFailure.ValidationFailure:
                    return ProvisionCategory.ValidationFailed;
                case ProvisionFailure.RetryRefusedByLeftover:
                    return ProvisionCategory.DatabaseCreationFailed;
                default:
                    throw new ArgumentOutOfRangeException(nameof(failure));
            }
        }

        /// <summary>FR-021: a refused failed mark is reported as database creation failed, whatever the original category.</summary>
        public static ProvisionCategory ForMarkFailedRefused(ProvisionCategory original)
        {
            return ProvisionCategory.DatabaseCreationFailed;
        }

        public static string Message(ProvisionCategory category, string quotedName)
        {
            switch (category)
            {
                case ProvisionCategory.InvalidInput:
                    return string.Format(CultureInfo.InvariantCulture, "Field '{0}' is not valid. {1}.", quotedName, Capitalise(CorrectTheField));
                case ProvisionCategory.CodeInUse:
                    return string.Format(CultureInfo.InvariantCulture, "Code '{0}' is already in use. {1}.", quotedName, Capitalise(ChooseAnotherCode));
                case ProvisionCategory.DatabaseCreationFailed:
                    return string.Format(CultureInfo.InvariantCulture, "Company '{0}' could not be created. {1}.", quotedName, Capitalise(TryAgainLater));
                case ProvisionCategory.MigrationFailed:
                    return string.Format(CultureInfo.InvariantCulture, "Company '{0}' could not be migrated. {1}.", quotedName, Capitalise(TryAgainLater));
                case ProvisionCategory.ValidationFailed:
                    return string.Format(CultureInfo.InvariantCulture, "Company '{0}' failed validation. {1}.", quotedName, Capitalise(TryAgainLater));
                default:
                    throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        public static string MarkFailedRefusedMessage(ProvisionCategory category, string catalogName)
        {
            return string.Format(CultureInfo.InvariantCulture, "Catalog '{0}' refused to record the failed status. {1}.", catalogName, Capitalise(DefaultAction(category)));
        }

        public static string LeftoverMessage(string databaseName)
        {
            return string.Format(CultureInfo.InvariantCulture, "Database '{0}' was not removed and is a possible leftover. Next step: {1}.", databaseName, RemoveLeftover);
        }

        private static string DefaultAction(ProvisionCategory category)
        {
            switch (category)
            {
                case ProvisionCategory.InvalidInput:
                    return CorrectTheField;
                case ProvisionCategory.CodeInUse:
                    return ChooseAnotherCode;
                case ProvisionCategory.DatabaseCreationFailed:
                case ProvisionCategory.MigrationFailed:
                case ProvisionCategory.ValidationFailed:
                    return TryAgainLater;
                default:
                    throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        private static string Capitalise(string phrase)
        {
            return char.ToUpperInvariant(phrase[0]) + phrase.Substring(1);
        }
    }
}
