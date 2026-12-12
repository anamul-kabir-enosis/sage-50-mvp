namespace Workshop.Contracts.Interop
{
    /// <summary>Parsed launcher start information.</summary>
    public sealed class StartInfo
    {
        public StartInfo(string reservedCompanyCode, bool selfTest, FaultPoints faults)
        {
            ReservedCompanyCode = reservedCompanyCode;
            SelfTest = selfTest;
            Faults = faults;
        }

        public string ReservedCompanyCode { get; }

        public bool SelfTest { get; }

        public FaultPoints Faults { get; }
    }
}
