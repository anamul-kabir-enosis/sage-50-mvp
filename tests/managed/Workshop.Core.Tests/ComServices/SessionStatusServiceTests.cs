using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Workshop.ComServices;

namespace Workshop.Core.Tests.ComServices
{
    [TestFixture]
    [Category("Unit")]
    public class SessionStatusServiceTests
    {
        private sealed class FakeSource : ISessionStatusProvider
        {
            private IReadOnlyList<string> _companies;

            internal SessionState CurrentState { get; set; }

            internal ActiveCompany Company { get; set; }

            internal string Token { get; set; }

            internal Exception Failure { get; set; }

            internal int CompaniesReads { get; private set; }

            public SessionState State => Failure == null ? CurrentState : throw Failure;

            public ActiveCompany ActiveCompany => Company;

            public string SessionId => Token;

            public IReadOnlyList<string> Companies
            {
                get
                {
                    CompaniesReads++;
                    return _companies;
                }
            }

            internal void SetCompanies(params string[] codes) => _companies = codes;
        }

        [Test]
        [Description("US2-AC1")]
        public void GetActiveCompany_ReadySource_ReturnsStateCompanyAndToken()
        {
            AssertReportsCompany(SessionState.Ready);
        }

        [TestCase(SessionState.Opening)]
        [TestCase(SessionState.Closing)]
        [Description("US2-AC2")]
        public void GetState_TransitionalStateWithoutCompany_ReturnsStateAndEmptyValues(SessionState current)
        {
            var service = ServiceOver(new FakeSource { CurrentState = current });

            service.GetState(out int state);
            service.GetActiveCompany(out string code, out string displayName);
            service.GetSessionId(out string token);

            Assert.That(state, Is.EqualTo((int)current), "RED: the state of the source is not reported");
            Assert.That(code, Is.Empty);
            Assert.That(displayName, Is.Empty);
            Assert.That(token, Is.Empty);
        }

        [Test]
        [Description("US2-AC4")]
        public void GetState_SourceFails_ThrowsSourceHResult()
        {
            var failure = new COMException("source", unchecked((int)0x80004005));
            var service = ServiceOver(new FakeSource { Failure = failure });

            Assert.That(() => service.GetState(out _),
                Throws.TypeOf<COMException>().With.Property("HResult").EqualTo(failure.HResult),
                "RED: the failure of the source does not reach the caller");
        }

        [Test]
        [Description("US2-AC6")]
        public void GetActiveCompany_ClosingSourceWithCompany_ReturnsStateCompanyAndToken()
        {
            AssertReportsCompany(SessionState.Closing);
        }

        [Test]
        [Description("US2-AC7")]
        public void ListCompanies_SourceHasCodes_ReturnsCodes()
        {
            var source = new FakeSource();
            source.SetCompanies("ALDER", "BIRCH");
            var service = ServiceOver(source);
            string[] codes = null;

            Assert.That(() => service.ListCompanies(out codes), Throws.Nothing, "RED: the company list is not returned");
            Assert.That(codes, Is.EqualTo(new[] { "ALDER", "BIRCH" }));
        }

        [Test]
        [Description("US2-AC8")]
        public void ListCompanies_SourceListIsEmpty_ReturnsNoCodes()
        {
            var source = new FakeSource();
            source.SetCompanies();
            var service = ServiceOver(source);
            string[] codes = null;

            Assert.That(() => service.ListCompanies(out codes), Throws.Nothing, "RED: an empty list is not returned as empty");
            Assert.That(codes, Is.Not.Null.And.Empty);
        }

        [Test]
        [Description("FR-004")]
        public void ListCompanies_SourceHasNoList_ThrowsNotImplemented()
        {
            var source = new FakeSource();
            var service = ServiceOver(source);

            Assert.That(() => service.ListCompanies(out _), Throws.TypeOf<NotImplementedException>());
            Assert.That(source.CompaniesReads, Is.EqualTo(1), "RED: the list of the source is not read");
        }

        // Contract guard: the values cross the COM boundary.
        [Test]
        [Description("FR-018")]
        public void SessionState_Values_AreTheContractValues()
        {
            Assert.That((int)SessionState.NoCompany, Is.EqualTo(0));
            Assert.That((int)SessionState.Opening, Is.EqualTo(1));
            Assert.That((int)SessionState.Ready, Is.EqualTo(2));
            Assert.That((int)SessionState.Closing, Is.EqualTo(3));
        }

        private static SessionStatusService ServiceOver(ISessionStatusProvider source)
        {
            return new SessionStatusService(source, null);
        }

        private static void AssertReportsCompany(SessionState current)
        {
            var service = ServiceOver(new FakeSource
            {
                CurrentState = current,
                Company = new ActiveCompany("ALDER", "Alder Workshop"),
                Token = "TOKEN-ALDER-001"
            });

            service.GetState(out int state);
            service.GetActiveCompany(out string code, out string displayName);
            service.GetSessionId(out string token);

            Assert.That(state, Is.EqualTo((int)current), "RED: the state of the source is not reported");
            Assert.That(code, Is.EqualTo("ALDER"));
            Assert.That(displayName, Is.EqualTo("Alder Workshop"));
            Assert.That(token, Is.EqualTo("TOKEN-ALDER-001"));
        }
    }
}
