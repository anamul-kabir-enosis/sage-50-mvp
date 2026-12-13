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

        [TearDown]
        public void StopHost()
        {
            SessionStatusHost.Stop();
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
