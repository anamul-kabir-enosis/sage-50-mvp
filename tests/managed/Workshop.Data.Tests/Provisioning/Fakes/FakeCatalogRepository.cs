using System;
using System.Collections.Generic;
using System.Linq;
using Workshop.Core.Company;
using Workshop.Data.Catalog;

namespace Workshop.Data.Tests.Provisioning.Fakes
{
    public sealed class FakeCatalogRepository : ICatalogRepository
    {
        private readonly List<CatalogRow> _rows = new List<CatalogRow>();

        public FakeCatalogRepository(List<string> callLog = null)
        {
            CallLog = callLog ?? new List<string>();
        }

        public List<string> CallLog { get; }

        /// <summary>When set, MarkFailed is refused and the row keeps its state.</summary>
        public bool RefuseMarkFailed { get; set; }

        /// <summary>When set, MarkReady is refused and the row keeps its provisioning state.</summary>
        public bool RefuseMarkReady { get; set; }

        /// <summary>When set, a reserve or takeover is refused by a CHECK constraint on this field.</summary>
        public string RejectInputField { get; set; }

        public void Seed(CatalogRow row)
        {
            _rows.Add(row);
        }

        public CatalogRow FindByCode(string code)
        {
            return _rows.FirstOrDefault(r => string.Equals(r.Code, code, StringComparison.OrdinalIgnoreCase));
        }

        public CatalogRow FindByCompanyId(Guid companyId)
        {
            CallLog.Add("find-id " + companyId);
            return _rows.FirstOrDefault(r => r.CompanyId == companyId);
        }

        public bool Reserve(CatalogRow row, bool takeover)
        {
            CallLog.Add((takeover ? "takeover " : "reserve ") + row.Code);
            if (RejectInputField != null)
            {
                throw new CatalogInputRejectedException(RejectInputField, "the catalog rejected the value");
            }

            if (!takeover)
            {
                if (_rows.Any(r => string.Equals(r.Code, row.Code, StringComparison.OrdinalIgnoreCase)))
                {
                    return false;
                }

                _rows.Add(row);
                return true;
            }

            CatalogRow existing = FindRow(row.CompanyId);
            if (existing == null || existing.Status != ProvisionState.Failed)
            {
                return false;
            }

            existing.Status = ProvisionState.Reserved;
            existing.CreatorOperationId = row.CreatorOperationId;
            existing.DisplayName = row.DisplayName;
            existing.FirstPostingDate = row.FirstPostingDate;
            return true;
        }

        public bool MarkProvisioning(Guid companyId, Guid operationId)
        {
            CallLog.Add("mark-provisioning " + companyId);
            return SetStatus(companyId, operationId, ProvisionState.Provisioning, keepPointer: true);
        }

        public bool MarkReady(Guid companyId, Guid operationId, int schemaVersion)
        {
            CallLog.Add("mark-ready " + companyId);
            CatalogRow row = FindRow(companyId);
            if (RefuseMarkReady || !SetStatus(companyId, operationId, ProvisionState.Ready, keepPointer: false))
            {
                return false;
            }

            row.SchemaVersion = schemaVersion;
            return true;
        }

        public bool MarkFailed(Guid companyId, Guid operationId, bool clearPointer)
        {
            CallLog.Add("mark-failed " + companyId);
            if (RefuseMarkFailed)
            {
                return false;
            }

            return SetStatus(companyId, operationId, ProvisionState.Failed, keepPointer: !clearPointer);
        }

        public bool ClearPointer(Guid companyId, Guid operationId)
        {
            CallLog.Add("clear-pointer " + companyId);
            CatalogRow row = FindRow(companyId);
            if (row == null || row.Status != ProvisionState.Failed || row.CreatorOperationId != operationId)
            {
                return false;
            }

            row.CreatorOperationId = null;
            return true;
        }

        public IReadOnlyList<CatalogRow> ListReady()
        {
            CallLog.Add("list-ready");
            return _rows.Where(r => r.Status == ProvisionState.Ready).ToList();
        }

        private CatalogRow FindRow(Guid companyId)
        {
            return _rows.FirstOrDefault(r => r.CompanyId == companyId);
        }

        private bool SetStatus(Guid companyId, Guid operationId, ProvisionState status, bool keepPointer)
        {
            CatalogRow row = FindRow(companyId);
            if (row == null || row.CreatorOperationId != operationId)
            {
                return false;
            }

            row.Status = status;
            if (!keepPointer)
            {
                row.CreatorOperationId = null;
            }

            return true;
        }
    }
}
