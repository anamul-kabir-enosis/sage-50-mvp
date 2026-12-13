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
    public class SessionStatusCountersTests
    {
        private sealed class RecordingLog : IInteropLog
        {
            internal List<string> Lines { get; } = new List<string>();

            public void Info(string text) => Lines.Add(text);

            public void Warn(string text) => Lines.Add(text);

            public void Error(string text) => Lines.Add(text);
        }

        [Test]
        [Description("FR-011")]
        public void Write_CallerHoldsInstance_CountsItAsLive()
        {
            var counters = new SessionStatusCounters();
            var log = new RecordingLog();
            var service = new SessionStatusService(new SessionStatusProvider(), null);
            counters.Add(service);

            IntPtr held = Marshal.GetIUnknownForObject(service);
            try
            {
                counters.Write(log);
                Assert.That(log.Lines, Is.EqualTo(new[] { "com counters activations=1 releases=0 instances=1" }),
                    "RED: a held instance is not counted as live");
            }
            finally
            {
                Marshal.Release(held);
            }

            log.Lines.Clear();
            counters.Write(log);
            Assert.That(log.Lines, Is.EqualTo(new[] { "com counters activations=1 releases=1 instances=0" }),
                "RED: a released instance is not counted as released");
        }
    }
}
