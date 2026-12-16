using System;
using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class FirstPostingDateTests
    {
        [Test]
        [Description("US3-AC11")]
        public void Parse_ImpossibleCalendarDate_IsRejected()
        {
            Assert.That(FirstPostingDate.Parse("2026-02-30").IsAccepted, Is.False, "RED: impossible date accepted");
        }

        [Test]
        [Description("US3-AC12")]
        public void Parse_LeapDay_IsAccepted()
        {
            FieldCheck<DateTime> result = FirstPostingDate.Parse("2028-02-29");

            Assert.That(result.IsAccepted, Is.True, "RED: leap day rejected");
            Assert.That(result.Value.Date, Is.EqualTo(new DateTime(2028, 2, 29)), "RED: leap day value wrong");
        }

        [Test]
        [Description("FR-020: the date has no time zone")]
        public void Parse_IsoDate_KeepsDateWithoutTimeZone()
        {
            FieldCheck<DateTime> result = FirstPostingDate.Parse("2026-12-16");

            Assert.That(result.IsAccepted, Is.True, "RED: ISO date rejected");
            Assert.That(result.Value.Kind, Is.EqualTo(DateTimeKind.Unspecified), "RED: date carries a time zone kind");
        }

        [Test]
        [Description("US3-AC16")]
        public void Parse_EmptyValue_IsRejected()
        {
            Assert.That(FirstPostingDate.Parse("").IsAccepted, Is.False, "RED: empty date accepted");
        }

        [Test]
        [Description("US3-AC17")]
        public void Parse_NonIsoForm_IsRejected()
        {
            Assert.That(FirstPostingDate.Parse("16/12/2026").IsAccepted, Is.False, "RED: non-ISO date accepted");
        }

        [Test]
        [Description("US3-AC18")]
        public void Parse_YearZero_IsRejected()
        {
            Assert.That(FirstPostingDate.Parse("0000-01-01").IsAccepted, Is.False, "RED: year zero accepted");
        }
    }
}
