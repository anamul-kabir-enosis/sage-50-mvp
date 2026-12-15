using System;
using System.Collections.Generic;

namespace Workshop.Contracts.Interop
{
    /// <summary>Parses launcher arguments. Pure.</summary>
    public static class StartInfoParser
    {
        public static StartInfo Parse(string[] args, bool isDebugBuild, string faultsEnv, IList<string> warnings)
        {
            string company = null;
            bool selfTest = false;
            string[] list = args ?? new string[0];
            for (int i = 0; i < list.Length; i++)
            {
                string arg = list[i];
                if (arg == "--company")
                {
                    if (i + 1 < list.Length)
                    {
                        company = list[++i];
                    }
                    else
                    {
                        warnings.Add("argument --company has no value and is ignored");
                    }
                }
                else if (arg == "--diagnostics-selftest" && isDebugBuild)
                {
                    selfTest = true;
                }
                else
                {
                    warnings.Add("unknown argument ignored: " + arg);
                }
            }
#if WSA_TEST_HOOKS
            return new StartInfo(company, selfTest, FaultPoints.Parse(isDebugBuild ? faultsEnv : null));
#else
            return new StartInfo(company, selfTest);
#endif
        }
    }
}
