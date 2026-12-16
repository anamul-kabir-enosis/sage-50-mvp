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
        }

        public CatalogRefusalTarget Target { get; }

        public CatalogRefusalPhase Phase { get; }

        public string InstallSql { get; private set; } = string.Empty;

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
