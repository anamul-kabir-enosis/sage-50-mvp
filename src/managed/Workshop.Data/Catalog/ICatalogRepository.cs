using System;
using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Data.Catalog
{
    /// <summary>One company row in the catalog database.</summary>
    public sealed class CatalogRow
    {
        public Guid CompanyId { get; set; }

        public string Code { get; set; }

        public string DisplayName { get; set; }

        public DateTime? FirstPostingDate { get; set; }

        public ProvisionState Status { get; set; }

        public Guid? CreatorOperationId { get; set; }

        public string DatabaseName { get; set; }

        public int? SchemaVersion { get; set; }
    }

    /// <summary>Catalog reads and writes (shape only; SQL is added in US1, parameterised Npgsql).</summary>
    public interface ICatalogRepository
    {
        CatalogRow FindByCode(string code);

        CatalogRow FindByCompanyId(Guid companyId);

        bool Reserve(CatalogRow row, bool takeover);

        bool MarkProvisioning(Guid companyId, Guid operationId);

        bool MarkReady(Guid companyId, Guid operationId, int schemaVersion);

        bool MarkFailed(Guid companyId, Guid operationId, bool clearPointer);

        bool ClearPointer(Guid companyId, Guid operationId);

        IReadOnlyList<CatalogRow> ListReady();
    }
}
