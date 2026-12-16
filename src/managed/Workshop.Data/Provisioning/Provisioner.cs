using System;
using Workshop.Core.Company;
using Workshop.Data.Catalog;
using Workshop.Data.Connections;
using Workshop.Data.Migrations;

namespace Workshop.Data.Provisioning
{
    /// <summary>Orchestrates the write order of Definitions: reserve, create, creator record, migrate, validate, mark ready. Any recoverable failure after CREATE runs the cleanup path.</summary>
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
        private readonly CompanyCallGate _gate;
        private readonly IDatabaseStateChecker _stateChecker;
        private readonly string _catalogName;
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
            ISessionTokenValidator tokens,
            IDatabaseStateChecker stateChecker,
            string catalogName,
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
            _gate = new CompanyCallGate(tokens);
            _stateChecker = stateChecker ?? throw new ArgumentNullException(nameof(stateChecker));
            _catalogName = catalogName ?? throw new ArgumentNullException(nameof(catalogName));
            _newGuid = newGuid ?? throw new ArgumentNullException(nameof(newGuid));
        }

        /// <summary>
        /// Runs Definitions for one request. The session token is checked before any work (FR-015, FR-016).
        /// </summary>
        public ProvisionResult Provision(ProvisionRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            Guid operation = _newGuid();

            try
            {
                return _gate.Run(request.SessionToken, () => ProvisionAfterGate(request, operation));
            }
            catch (SessionTokenRefusedException)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.SessionToken), "session token", "the session token is missing or not valid");
            }
        }

        private ProvisionResult ProvisionAfterGate(ProvisionRequest request, Guid operation)
        {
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

            CatalogRow existing;
            try
            {
                existing = _catalog.FindByCode(code.Value);
            }
            catch (Exception)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), code.Value, "the catalog could not be read");
            }

            Guid companyId;
            DatabaseName database;
            ProvisionResult held;
            if (existing != null && existing.Status == ProvisionState.Failed)
            {
                companyId = existing.CompanyId;
                database = DatabaseName.Create(existing.DatabaseName);
                held = TakeOver(operation, code.Value, name.Value, date.Value, existing);
            }
            else
            {
                companyId = _newGuid();
                database = CompanyDatabaseFor(companyId);
                held = ReserveNew(operation, companyId, database, code.Value, name.Value, date.Value);
            }

            if (held != null)
            {
                return held;
            }

            // Creation refused: nothing of this attempt exists on the server, so the pointer is cleared (creator-record lifecycle).
            if (!Attempt(() => _databases.Create(database)))
            {
                return MarkFailed(operation, companyId, code.Value, ProvisionCategoryMap.For(ProvisionFailure.CreateRefused), "the server refused to create the company database", null);
            }

            Record(operation, code.Value, "create");

            if (!Attempt(() => _creatorRecords.Write(new CreatorRecord { CompanyId = companyId, OperationId = operation, DatabaseName = database.Value })))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.CreatorRecordRefused), "the creator record could not be written");
            }

            Record(operation, code.Value, "record");

            if (!TryCatalog(() => _catalog.MarkProvisioning(companyId, operation)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), "the catalog did not record the provisioning status");
            }

            Record(operation, code.Value, "mark-provisioning");

            if (!Attempt(() => Reach(FaultHook.AfterCreateDb)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.FailureAfterCreate), "an injected failure point stopped the attempt");
            }

            if (!Attempt(() => _migrator.Migrate(database)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.MigrationFailure), "the schema could not be applied");
            }

            Record(operation, code.Value, "migrate");

            CompanyProvisioner company;
            try
            {
                company = _companyFor(database);
            }
            catch (Exception)
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.MigrationFailure), "the company database could not be opened");
            }

            CompanyStepOutcome profile = null;
            if (!Attempt(() => profile = company.WriteProfile(companyId, code.Value, name.Value, date.Value)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.MigrationFailure), "the company profile could not be written");
            }

            if (!profile.IsSuccess)
            {
                return CleanUp(operation, companyId, code.Value, database, profile.Category.Value, profile.Detail);
            }

            Record(operation, code.Value, "profile");

            if (!Attempt(() => Reach(FaultHook.Migrate)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.MigrationFailure), "an injected failure point stopped the attempt");
            }

            CompanyStepOutcome validation = null;
            if (!Attempt(() => validation = company.ValidateCompany(companyId)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.ValidationFailure), "the company database could not be validated");
            }

            if (!validation.IsSuccess)
            {
                return CleanUp(operation, companyId, code.Value, database, validation.Category.Value, validation.Detail);
            }

            Record(operation, code.Value, "validate");

            if (!Attempt(() => Reach(FaultHook.Validate)) || !Attempt(() => Reach(FaultHook.BeforeReady)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.ValidationFailure), "an injected failure point stopped the attempt");
            }

            if (!TryCatalog(() => _catalog.MarkReady(companyId, operation, ProvisioningSchema.RequiredVersion)))
            {
                return CleanUp(operation, companyId, code.Value, database, ProvisionCategoryMap.For(ProvisionFailure.MarkReadyRefused), "the catalog did not record the ready status");
            }

            Record(operation, code.Value, "ready");
            return ProvisionResult.Succeeded(operation, companyId, ProvisioningSchema.RequiredVersion);
        }

        /// <summary>Reserves a row for a code that no row holds. Returns the refusal, or null when reserved.</summary>
        private ProvisionResult ReserveNew(Guid operation, Guid companyId, DatabaseName database, string code, string name, DateTime date)
        {
            var row = new CatalogRow
            {
                CompanyId = companyId,
                Code = code,
                DisplayName = name,
                FirstPostingDate = date,
                Status = ProvisionState.Reserved,
                CreatorOperationId = operation,
                DatabaseName = database.Value,
            };

            bool reserved;
            try
            {
                reserved = _catalog.Reserve(row, false);
            }
            catch (CatalogInputRejectedException rejected)
            {
                return Fail(operation, ProvisionCategory.InvalidInput, rejected.Field, rejected.Message);
            }
            catch (Exception)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), code, "the catalog could not reserve the code");
            }

            if (!reserved)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CodeHeldByRow), code, null);
            }

            Record(operation, code, "reserve");
            return null;
        }

        /// <summary>
        /// Retry for a failed row. With a creator pointer, the database state decides: exists or unknown refuses the retry and names the database (FR-019); verified absent clears the pointer first. Then the row is taken over with its identity and database name (FR-012). Returns the refusal, or null when taken over.
        /// </summary>
        private ProvisionResult TakeOver(Guid operation, string code, string name, DateTime date, CatalogRow failed)
        {
            if (failed.CreatorOperationId.HasValue)
            {
                DatabaseState state = CheckState(DatabaseName.Create(failed.DatabaseName));
                Log(operation, code, "state", state.ToString().ToLowerInvariant(), null, null);

                if (DatabaseStateDecision.Decide(state) != CleanupOutcome.Cleared)
                {
                    string reason = state == DatabaseState.Unknown
                        ? "the state of the earlier database could not be verified"
                        : "an earlier attempt left its database in place";
                    return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.RetryRefusedByLeftover), code, reason, failed.DatabaseName);
                }

                Guid previous = failed.CreatorOperationId.Value;
                bool cleared = TryCatalog(() => _catalog.ClearPointer(failed.CompanyId, previous));
                Log(operation, code, "clear-pointer", cleared ? "ok" : "refused", null, null);
                if (!cleared)
                {
                    return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), code, "the catalog did not clear the creator pointer");
                }
            }

            var row = new CatalogRow
            {
                CompanyId = failed.CompanyId,
                Code = code,
                DisplayName = name,
                FirstPostingDate = date,
                CreatorOperationId = operation,
                DatabaseName = failed.DatabaseName,
            };

            bool taken;
            try
            {
                taken = _catalog.Reserve(row, true);
            }
            catch (CatalogInputRejectedException rejected)
            {
                return Fail(operation, ProvisionCategory.InvalidInput, rejected.Field, rejected.Message);
            }
            catch (Exception)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CatalogWriteRefused), code, "the catalog could not take the code over");
            }

            if (!taken)
            {
                return Fail(operation, ProvisionCategoryMap.For(ProvisionFailure.CodeHeldByRow), code, null);
            }

            Record(operation, code, "takeover");
            return null;
        }

        /// <summary>
        /// Failure after CREATE: remove only this attempt's database (creator record and name must match), check its state, then apply the leftover rule (FR-010, FR-011, FR-019).
        /// </summary>
        private ProvisionResult CleanUp(Guid operation, Guid companyId, string code, DatabaseName database, ProvisionCategory category, string detail)
        {
            RemoveOwnDatabase(operation, code, database);

            DatabaseState state = CheckState(database);
            Log(operation, code, "state", state.ToString().ToLowerInvariant(), null, null);

            CleanupOutcome outcome = DatabaseStateDecision.Decide(state);
            string leftover = outcome == CleanupOutcome.Cleared ? null : database.Value;
            return MarkFailed(operation, companyId, code, category, detail, leftover);
        }

        private void RemoveOwnDatabase(Guid operation, string code, DatabaseName database)
        {
            bool dropped;
            try
            {
                CreatorRecord record = _creatorRecords.Read(database.Value);
                dropped = _databases.DropOwned(database, database.Value, operation, record);
            }
            catch (Exception)
            {
                dropped = false;
            }

            Log(operation, code, "remove", dropped ? "ok" : "refused", null, null);
        }

        private DatabaseState CheckState(DatabaseName database)
        {
            try
            {
                return _stateChecker.Check(database);
            }
            catch (Exception)
            {
                return DatabaseState.Unknown;
            }
        }

        /// <summary>Marks the row failed. The pointer is cleared only when no leftover is named. A refused write keeps the prior state and names the catalog.</summary>
        private ProvisionResult MarkFailed(Guid operation, Guid companyId, string code, ProvisionCategory category, string detail, string leftover)
        {
            bool clearPointer = leftover == null;
            bool marked = TryCatalog(() => _catalog.MarkFailed(companyId, operation, clearPointer));
            Log(operation, code, "mark-failed", marked ? "ok" : "refused", category, leftover);

            if (!marked)
            {
                string refusal = ProvisionCategoryMap.MarkFailedRefusedMessage(category, _catalogName);
                if (leftover != null)
                {
                    refusal += " " + ProvisionCategoryMap.LeftoverMessage(leftover);
                }

                return ProvisionResult.Failed(operation, ProvisionCategoryMap.ForMarkFailedRefused(category), refusal);
            }

            return Fail(operation, category, code, detail, leftover);
        }

        private static ProvisionResult Fail(Guid operation, ProvisionCategory category, string quotedName, string detail, string leftoverName = null)
        {
            string message = ProvisionCategoryMap.Message(category, quotedName);
            if (!string.IsNullOrEmpty(detail))
            {
                message += " Reason: " + detail + ".";
            }

            if (leftoverName != null)
            {
                message += " " + ProvisionCategoryMap.LeftoverMessage(leftoverName);
            }

            return ProvisionResult.Failed(operation, category, message);
        }

        private void Record(Guid operation, string code, string step)
        {
            Log(operation, code, step, "ok", null, null);
        }

        private void Log(Guid operation, string code, string step, string outcome, ProvisionCategory? category, string leftoverName)
        {
            _log.Write(new ProvisionLogEvent(DateTime.UtcNow, operation, code, step, outcome, category, leftoverName));
            _progress.Report(step);
        }

        private static bool Attempt(Action step)
        {
            try
            {
                step();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool TryCatalog(Func<bool> write)
        {
            try
            {
                return write();
            }
            catch (Exception)
            {
                return false;
            }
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
            IProvisionProgress progress,
            ISessionTokenValidator tokens)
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
                tokens,
                new DatabaseStateChecker(settings, new ProvisionOptions()),
                catalog.Value,
                Guid.NewGuid,
                MigrationRunner.SupportedSchemaVersion);
        }
    }
}
