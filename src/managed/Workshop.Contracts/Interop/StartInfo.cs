namespace Workshop.Contracts.Interop
{
    /// <summary>Parsed launcher start information.</summary>
    public sealed class StartInfo
    {
#if WSA_TEST_HOOKS
        public StartInfo(string reservedCompanyCode, bool selfTest, FaultPoints faults)
        {
            ReservedCompanyCode = reservedCompanyCode;
            SelfTest = selfTest;
            Faults = faults;
        }
#else
        public StartInfo(string reservedCompanyCode, bool selfTest)
        {
            ReservedCompanyCode = reservedCompanyCode;
            SelfTest = selfTest;
        }
#endif

        public string ReservedCompanyCode { get; }

        public bool SelfTest { get; }

#if WSA_TEST_HOOKS
        public FaultPoints Faults { get; }
#endif
    }
}
