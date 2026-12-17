#if WSA_TEST_HOOKS
using System;

namespace Workshop.Contracts.Testing
{
    public enum CatalogRefusalTarget
    {
        Ready,
        Failed,
        All,
    }

    public enum CatalogRefusalPhase
    {
        BeforeCreate,
        AfterCreate,
    }

    /// <summary>The catalog write refusal that provision.catalog_refusal selects.</summary>
    public sealed class CatalogRefusal
    {
        private CatalogRefusal(CatalogRefusalTarget target, CatalogRefusalPhase phase)
        {
            Target = target;
            Phase = phase;
            InstallSql = SelectInstallSql(target, phase);
            RemoveSql = DropSql;
        }

        public CatalogRefusalTarget Target { get; }

        public CatalogRefusalPhase Phase { get; }

        /// <summary>Creates wsa_test_catalog_refusal and tr_company_wsa_test_refusal on company; a fixed literal, safe to run again. It raises an error and installs nothing unless the database name starts with wsa_test_.</summary>
        public string InstallSql { get; private set; } = string.Empty;

        /// <summary>Drops the trigger and its function.</summary>
        public string RemoveSql { get; private set; } = string.Empty;

        /// <summary>Reads refuse:target=...:phase=...; null when the text is not valid.</summary>
        public static CatalogRefusal Parse(string action)
        {
            string[] parts = (action ?? string.Empty).Split(':');
            if (parts.Length != 3 || parts[0] != "refuse")
            {
                return null;
            }

            string target = null;
            string phase = null;
            for (int index = 1; index < parts.Length; index++)
            {
                string part = parts[index];
                if (part.StartsWith("target=", StringComparison.Ordinal) && target == null)
                {
                    target = part.Substring("target=".Length);
                }
                else if (part.StartsWith("phase=", StringComparison.Ordinal) && phase == null)
                {
                    phase = part.Substring("phase=".Length);
                }
                else
                {
                    return null;
                }
            }

            CatalogRefusalTarget parsedTarget;
            CatalogRefusalPhase parsedPhase;
            if (!TryTarget(target, out parsedTarget) || !TryPhase(phase, out parsedPhase))
            {
                return null;
            }

            if (parsedPhase == CatalogRefusalPhase.BeforeCreate && parsedTarget != CatalogRefusalTarget.All)
            {
                return null;
            }

            return new CatalogRefusal(parsedTarget, parsedPhase);
        }

        private const string DropTriggerSql = "DROP TRIGGER IF EXISTS tr_company_wsa_test_refusal ON company;";

        private const string DropFunctionSql = "DROP FUNCTION IF EXISTS wsa_test_catalog_refusal();";

        private const string DropSql = DropTriggerSql + "\n" + DropFunctionSql;

        // Stops the script, so with ON_ERROR_STOP or one command nothing of the install runs on another database.
        private const string GuardSql =
            "DO $$ BEGIN IF left(current_database(), 9) <> 'wsa_test_' THEN "
            + "RAISE EXCEPTION 'wsa_test_catalog_refusal install refused: database % is not a test database (the name must start with wsa_test_)', current_database(); "
            + "END IF; END $$;\n";

        private const string Refuse =
            "RAISE EXCEPTION 'tr_company_wsa_test_refusal: % on company refused by the catalog refusal trigger; remove it with: "
            + DropTriggerSql + " " + DropFunctionSql + "', TG_OP;";

        private const string ReserveTakeoverCondition = "OLD.status = 'failed' AND NEW.status = 'reserved'";

        private const string ReadyCondition = "OLD.status = 'provisioning' AND NEW.status = 'ready'";

        private const string FailedCondition =
            "(OLD.status IN ('reserved', 'provisioning') AND NEW.status = 'failed') "
            + "OR (OLD.status = 'failed' AND NEW.status = 'failed' "
            + "AND OLD.provisioning_operation_id IS NOT NULL AND NEW.provisioning_operation_id IS NULL)";

        private const string CreateTrigger =
            "CREATE TRIGGER tr_company_wsa_test_refusal BEFORE INSERT OR UPDATE ON company "
            + "FOR EACH ROW EXECUTE FUNCTION wsa_test_catalog_refusal();";

        // OLD is not assigned in an insert, so the update conditions sit inside their own branch.
        private static string Function(string insertRefused, string updateCondition)
        {
            return GuardSql + DropSql + "\n"
                + "CREATE FUNCTION wsa_test_catalog_refusal() RETURNS trigger LANGUAGE plpgsql AS $$\n"
                + "BEGIN\n"
                + (insertRefused == null ? string.Empty : "    IF TG_OP = 'INSERT' THEN " + insertRefused + " END IF;\n")
                + "    IF TG_OP = 'UPDATE' THEN\n"
                + "        IF " + updateCondition + " THEN " + Refuse + " END IF;\n"
                + "    END IF;\n"
                + "    RETURN NEW;\n"
                + "END\n"
                + "$$;\n"
                + CreateTrigger;
        }

        private static string SelectInstallSql(CatalogRefusalTarget target, CatalogRefusalPhase phase)
        {
            if (phase == CatalogRefusalPhase.BeforeCreate)
            {
                return Function(Refuse, ReserveTakeoverCondition);
            }

            switch (target)
            {
                case CatalogRefusalTarget.Ready:
                    return Function(null, ReadyCondition);
                case CatalogRefusalTarget.Failed:
                    return Function(null, FailedCondition);
                default:
                    return Function(null, "(" + ReadyCondition + ") OR (" + FailedCondition + ")");
            }
        }

        private static bool TryTarget(string text, out CatalogRefusalTarget target)
        {
            target = CatalogRefusalTarget.Ready;
            switch (text)
            {
                case "ready":
                    return true;
                case "failed":
                    target = CatalogRefusalTarget.Failed;
                    return true;
                case "all":
                    target = CatalogRefusalTarget.All;
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryPhase(string text, out CatalogRefusalPhase phase)
        {
            phase = CatalogRefusalPhase.BeforeCreate;
            switch (text)
            {
                case "before_create":
                    return true;
                case "after_create":
                    phase = CatalogRefusalPhase.AfterCreate;
                    return true;
                default:
                    return false;
            }
        }
    }
}
#endif
