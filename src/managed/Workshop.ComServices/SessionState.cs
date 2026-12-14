namespace Workshop.ComServices
{
    /// <summary>State of the company session, with the values that cross the COM boundary.</summary>
    public enum SessionState
    {
        NoCompany = 0,
        Opening = 1,
        Ready = 2,
        Closing = 3
    }
}
