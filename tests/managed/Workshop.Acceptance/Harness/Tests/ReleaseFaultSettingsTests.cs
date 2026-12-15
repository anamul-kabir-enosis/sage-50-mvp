#if !WSA_TEST_HOOKS
using System.Collections.Generic;
using NUnit.Framework;

namespace Workshop.Acceptance.Harness.Tests
{
    /// <summary>A build without fault hooks, run with -Configuration Release; it needs no input.</summary>
    [TestFixture]
    [Category("UI")]
    public class ReleaseFaultSettingsTests : AcceptanceCheck
    {
        /// <summary>The startup fault settings change nothing: the application starts, logs and closes.</summary>
        [Test]
        [Description("US2-AC6")]
        public void Release_StartupFaultSettings_AreIgnored()
        {
            var application = Scope.Launch(environment: new Dictionary<string, string>
            {
                {
                    "WSA_FAULTS",
                    "launcher.unhandled_error:throw,launcher.log_folder_unavailable:fail,shell.start_failure:fail,"
                        + "view.hello_open_failure:throw"
                },
            });
            Assert.That(application.ProcessId, Is.GreaterThan(0), "the application was not started");

            application.WaitForMainWindow();
            application.RequestClose();

            Assert.That(application.WaitForExit(), Is.EqualTo(0), "the exit code is not 0");
            Assert.That(application.ReadLog(), Does.Contain("process-start"), "the application wrote no log file");
        }
    }
}
#endif
