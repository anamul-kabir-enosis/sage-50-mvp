using System;

namespace Workshop.Data.Catalog
{
    /// <summary>The catalog refused a value through a CHECK constraint. Field names the input field as the user sees it (FR-003).</summary>
    public sealed class CatalogInputRejectedException : Exception
    {
        public CatalogInputRejectedException(string field, string reason)
            : base(reason)
        {
            Field = field;
        }

        public string Field { get; }
    }
}
