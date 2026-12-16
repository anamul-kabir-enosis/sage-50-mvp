using System;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Connections;
using Workshop.Data.Migrations;

namespace Workshop.Data.Provisioning
{
    /// <summary>Orchestrates the write order of Definitions: reserve, create, creator record, migrate, validate, mark ready.</summary>
    public sealed class Provisioner
    {
        private const string CompanyDatabasePrefix = "wsa_c_";

        private readonly ICatalogRepository _catalog;
        private readonly DatabaseCreator _databases;
        private readonly ICreatorRecordStore _creatorRecords;
        private readonly ICompanyMigrator _migrator;
        private readonly Func<DatabaseName, CompanyProvisioner> _companyFor;
        private readonly IProvisionFaultPoints _faultPoints;
        private readonly IProvisionLog _log;
        private readonly IProvisionProgress _progress;
        private readonly Func<Guid> _newGuid;

        public Provisioner(
            ICatalogRepository catalog,
            DatabaseCreator databases,
            ICreatorRecordStore creatorRecords,
            ICompanyMigrator migrator,
            Func<DatabaseName, CompanyProvisioner> companyFor,
            IProvisionFaultPoints faultPoints,
            IProvisionLog log,
            IProvisionProgress progress,
            Func<Guid> newGuid,
            int supportedSchemaVersion)
        {
            if (supportedSchemaVersion != ProvisioningSchema.RequiredVersion)
            {
                throw new InvalidOperationException(
                    "The migration set supports schema version " + supportedSchemaVersion + " but provisioning requires " + ProvisioningSchema.RequiredVersion + ".");
            }

            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _databases = databases ?? throw new ArgumentNullException(nameof(databases));
            _creatorRecords = creatorRecords ?? throw new ArgumentNullException(nameof(creatorRecords));
            _migrator = migrator ?? throw new ArgumentNullException(nameof(migrator));
            _companyFor = companyFor ?? throw new ArgumentNullException(nameof(companyFor));
            _faultPoints = faultPoints ?? throw new ArgumentNullException(nameof(faultPoints));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _newGuid = newGuid ?? throw new ArgumentNullException(nameof(newGuid));
        }

        /// <summary>
        /// Runs the success path of Definitions. Failure cleanup and the leftover rule belong to the removal path (US2) and are not run here.
        /// </summary>
        public ProvisionResult Provision(ProvisionRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            Guid operation = _newGuid();

            FieldCheck<string> code = CompanyCode.Validate(request.Code);
            if (!code.IsAccepted)
            {
                return Fail(operation, ProvisionCategory.InvalidInput, "code", code.Reason);
            }

            FieldCheck<string> name = CompanyDisplayName.Validate(request.DisplayName);
            if (!name.IsAccepted)
            {
                return Fail(operation, ProvisionCategory.InvalidInput, "display name", name.Reason);
            }

            FieldCheck<DateTime> date = FirstPostingDate.Parse(request.FirstPostingDate);
            if (!date.IsAccepted)
            {
                return Fail(operation, ProvisionCategory.InvalidInput, "first posting date", date.Reason);
            }

            Guid companyId = _newGuid();
            DatabaseName database = CompanyDatabaseFor(companyId);

            var row = new CatalogRow
            {
                CompanyId = companyId,
                Code = code.Value,
                DisplayName = name.Value,
                FirstPostingDate = date.Value,
                Status = ProvisionState.Reserved,
                CreatorOperationId = operation,
                DatabaseName = database.Value,
            };

            if (!_catalog.Reserve(row, false))
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CodeHeldByRow), code.Value, null);
            }

            Record(operation, code.Value, "reserve");

            _databases.Create(database);
            Record(operation, code.Value, "create");

            _creatorRecords.Write(new CreatorRecord { CompanyId = companyId, OperationId = operation, DatabaseName = database.Value });
            Record(operation, code.Value, "record");

            if (!_catalog.MarkProvisioning(companyId, operation))
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), code.Value, "the catalog did not record the provisioning status");
            }

            Record(operation, code.Value, "mark-provisioning");
            Reach(FaultHook.AfterCreateDb);

            _migrator.Migrate(database);
            Record(operation, code.Value, "migrate");

            CompanyProvisioner company = _companyFor(database);
            CompanyStepOutcome profile = company.WriteProfile(companyId, code.Value, name.Value, date.Value);
            if (!profile.IsSuccess)
            {
                return Fail(operation, profile.Category.Value, code.Value, profile.Detail);
            }

            Record(operation, code.Value, "profile");
            Reach(FaultHook.Migrate);

            CompanyStepOutcome validation = company.ValidateCompany(companyId);
            if (!validation.IsSuccess)
            {
                return Fail(operation, validation.Category.Value, code.Value, validation.Detail);
            }

            Record(operation, code.Value, "validate");
            Reach(FaultHook.Validate);
            Reach(FaultHook.BeforeReady);

            if (!_catalog.MarkReady(companyId, operation, ProvisioningSchema.RequiredVersion))
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.MarkReadyRefused), code.Value, "the catalog did not record the ready status");
            }

            Record(operation, code.Value, "ready");
            return ProvisionResult.Succeeded(operation, companyId, ProvisioningSchema.RequiredVersion);
        }

        private static ProvisionResult Fail(Guid operation, ProvisionCategory category, string quotedName, string detail)
        {
            string message = ProvisionCategoryMap.Message(category, quotedName);
            if (!string.IsNullOrEmpty(detail))
            {
                message += " Reason: " + detail + ".";
            }

            return ProvisionResult.Failed(operation, category, message);
        }

        private void Record(Guid operation, string code, string step)
        {
            _log.Write(new ProvisionLogEvent(DateTime.UtcNow, operation, code, step, "ok", null, null));
            _progress.Report(step);
        }

        private enum FaultHook
        {
            AfterCreateDb,
            Migrate,
            Validate,
            BeforeReady,
        }

        private void Reach(FaultHook hook)
        {
#if WSA_TEST_HOOKS
            _faultPoints.Reach(FaultPointName(hook));
#else
            GC.KeepAlive(_faultPoints);
#endif
        }

#if WSA_TEST_HOOKS
        private static string FaultPointName(FaultHook hook)
        {
            switch (hook)
            {
                case FaultHook.AfterCreateDb:
                    return "provision.after_create_db";
                case FaultHook.Migrate:
                    return "provision.migrate";
                case FaultHook.Validate:
                    return "provision.validate";
                case FaultHook.BeforeReady:
                    return "provision.before_ready";
                default:
                    throw new ArgumentOutOfRangeException(nameof(hook));
            }
        }
#endif

        /// <summary>The company database name for a company identity: wsa_c_ plus 32 lower-case hex digits (FR-006).</summary>
        public static DatabaseName CompanyDatabaseFor(Guid companyId)
        {
            return DatabaseName.Create(CompanyDatabasePrefix + companyId.ToString("N"));
        }

        public static Provisioner Create(
            ConnectionSettings settings,
            DatabaseName catalog,
            IProvisionFaultPoints faultPoints,
            IProvisionLog log,
            IProvisionProgress progress)
        {
            return new Provisioner(
                new CatalogRepository(settings, catalog),
                new DatabaseCreator(new NpgsqlAdminConnection(settings)),
                new CreatorRecordStore(settings),
                new CompanyMigrator(settings),
                database => new CompanyProvisioner(
                    new CompanyDatabaseReader(settings, database),
                    new CompanyDatabaseWriter(settings, database)),
                faultPoints,
                log,
                progress,
                Guid.NewGuid,
                MigrationRunner.SupportedSchemaVersion);
        }
    }
}
