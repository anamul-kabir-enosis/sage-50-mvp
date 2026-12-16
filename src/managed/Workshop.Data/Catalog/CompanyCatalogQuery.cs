using System;
using System.Collections.Generic;
using Workshop.Core.Company;

namespace Workshop.Data.Catalog
{
    /// <summary>The chooser reads (ListReady, Find). Each read runs only after CompanyCallGate accepts the session token (FR-016).</summary>
    public sealed class CompanyCatalogQuery
    {
        private readonly ICatalogRepository _catalog;
        private readonly CompanyCallGate _gate;

        public CompanyCatalogQuery(ICatalogRepository catalog, ISessionTokenValidator tokens)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _gate = new CompanyCallGate(tokens ?? throw new ArgumentNullException(nameof(tokens)));
        }

        /// <summary>Ready companies only, in code order. A refused token raises SessionTokenRefusedException before any read.</summary>
        public IReadOnlyList<CatalogRow> ListReady(string sessionToken)
        {
            return _gate.Run(sessionToken, () => _catalog.ListReady());
        }

        /// <summary>The company identity's row, or null when no company has that identity. A refused token raises SessionTokenRefusedException before any read.</summary>
        public CatalogRow Find(string sessionToken, Guid companyId)
        {
            return _gate.Run(sessionToken, () => _catalog.FindByCompanyId(companyId));
        }
    }
}
