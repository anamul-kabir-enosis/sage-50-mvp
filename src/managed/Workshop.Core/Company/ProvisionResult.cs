using System;

namespace Workshop.Core.Company
{
    /// <summary>Typed provisioning request. Values are the raw trainee input; the rules validate them.</summary>
    public sealed class ProvisionRequest
    {
        public ProvisionRequest(string displayName, string code, string firstPostingDate, string sessionToken)
        {
            DisplayName = displayName;
            Code = code;
            FirstPostingDate = firstPostingDate;
            SessionToken = sessionToken;
        }

        public string DisplayName { get; }

        public string Code { get; }

        public string FirstPostingDate { get; }

        public string SessionToken { get; }
    }

    /// <summary>Typed provisioning result: a category and message on failure; company identity and schema version on success.</summary>
    public sealed class ProvisionResult
    {
        private ProvisionResult(bool isSuccess, Guid operationId, ProvisionCategory? category, string message, Guid? companyId, int? schemaVersion)
        {
            IsSuccess = isSuccess;
            OperationId = operationId;
            Category = category;
            Message = message;
            CompanyId = companyId;
            SchemaVersion = schemaVersion;
        }

        public bool IsSuccess { get; }

        public Guid OperationId { get; }

        public ProvisionCategory? Category { get; }

        public string Message { get; }

        public Guid? CompanyId { get; }

        public int? SchemaVersion { get; }

        public static ProvisionResult Succeeded(Guid operationId, Guid companyId, int schemaVersion)
        {
            return new ProvisionResult(true, operationId, null, null, companyId, schemaVersion);
        }

        public static ProvisionResult Failed(Guid operationId, ProvisionCategory category, string message)
        {
            return new ProvisionResult(false, operationId, category, message, null, null);
        }
    }

    public static class ProvisionResultMapping
    {
        /// <summary>Stable integer code of a category, as the bridge carries it (PO-13, interim for CC-4).</summary>
        public static int BridgeCode(ProvisionCategory category)
        {
            switch (category)
            {
                case ProvisionCategory.InvalidInput:
                    return 1;
                case ProvisionCategory.CodeInUse:
                    return 2;
                case ProvisionCategory.DatabaseCreationFailed:
                    return 3;
                case ProvisionCategory.MigrationFailed:
                    return 4;
                case ProvisionCategory.ValidationFailed:
                    return 5;
                default:
                    throw new ArgumentOutOfRangeException(nameof(category));
            }
        }
    }
}
