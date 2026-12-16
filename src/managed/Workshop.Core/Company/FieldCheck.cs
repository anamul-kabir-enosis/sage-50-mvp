namespace Workshop.Core.Company
{
    /// <summary>Result of one field rule: accepted with a normalised value, or refused with a reason.</summary>
    public sealed class FieldCheck<T>
    {
        public FieldCheck(bool isAccepted, T value, string reason)
        {
            IsAccepted = isAccepted;
            Value = value;
            Reason = reason;
        }

        public bool IsAccepted { get; }

        public T Value { get; }

        public string Reason { get; }
    }
}
