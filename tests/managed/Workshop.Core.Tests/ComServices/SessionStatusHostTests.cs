using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Workshop.ComServices;
using Workshop.Contracts.Interop;

namespace Workshop.Core.Tests.ComServices
{
    [TestFixture]
    [Category("Unit")]
    public class SessionStatusHostTests
    {
        private sealed class RecordingLog : IInteropLog
        {
            internal List<string> Lines { get; } = new List<string>();

            public void Info(string text) => Lines.Add("INFO " + text);

            public void Warn(string text) => Lines.Add("WARN " + text);

            public void Error(string text) => Lines.Add("ERROR " + text);
        }

        private IntPtr _held;

        [TearDown]
        public void StopHost()
        {
            if (_held != IntPtr.Zero)
            {
                Marshal.Release(_held);
                _held = IntPtr.Zero;
            }

            SessionStatusHost.Stop();
        }

        [Test]
        [Description("FR-008")]
        public void Stop_CallerHoldsInstance_WarnsAndReturnsFalse()
        {
            var log = new RecordingLog();
            SessionStatusHost.Start(log, true);
            _held = Marshal.GetIUnknownForObject(new SessionStatusService());

            bool stopped = SessionStatusHost.Stop();

            Assert.That(log.Lines, Has.Member("WARN com exit instances=1 revoked=true"),
                "RED: the held instance is not reported at exit");
            Assert.That(stopped, Is.False, "RED: Stop reports success while an instance is held");
        }

        [Test]
        [Description("FR-012")]
        public void Stop_RevocationThrows_LogsHResultAndReturnsFalse()
        {
            var log = new RecordingLog();
            SessionStatusHost.Start(log, true, () => 1,
                cookie => throw new COMException("revocation", unchecked((int)0x80004005)));
            bool stopped = true;

            Assert.That(() => stopped = SessionStatusHost.Stop(), Throws.Nothing, "RED: a revocation failure leaves Stop");
            Assert.That(log.Lines, Has.Member("ERROR com exit instances=0 revoked=false hr=0x80004005"),
                "RED: the revocation failure is not logged with its HRESULT");
            Assert.That(stopped, Is.False, "RED: Stop reports success after a failed revocation");
        }

        [Test]
        [Description("US1-AC4")]
        public void Start_RegistrationThrows_LogsHResultAndReturns()
        {
            var log = new RecordingLog();

            Assert.That(
                () => SessionStatusHost.Start(log, true, () => throw new COMException("registration", unchecked((int)0x80004005))),
                Throws.Nothing,
                "RED: a registration failure leaves Start");
            Assert.That(log.Lines, Has.Member("ERROR com registration failed hr=0x80004005"),
                "RED: the registration failure is not logged with its HRESULT");
        }
    }
}
