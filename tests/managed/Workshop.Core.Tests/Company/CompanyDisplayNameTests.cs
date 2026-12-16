using System;
using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class CompanyDisplayNameTests
    {
        [Test]
        [Description("US3-AC9")]
        public void Validate_SixtyCodePoints_IsAccepted()
        {
            Assert.That(CompanyDisplayName.Validate(new string('A', 60)).IsAccepted, Is.True, "RED: 60 code points rejected");
        }

        [Test]
        [Description("US3-AC10")]
        public void Validate_SixtyOneCodePoints_IsRejected()
        {
            Assert.That(CompanyDisplayName.Validate(new string('A', 61)).IsAccepted, Is.False, "RED: 61 code points accepted");
        }

        [Test]
        [Description("US3-AC15: a non-BMP character counts as one code point")]
        public void Validate_FiftyNineLettersThenNonBmp_IsAccepted()
        {
            string name = new string('A', 59) + char.ConvertFromUtf32(0x1F600);

            Assert.That(CompanyDisplayName.Validate(name).IsAccepted, Is.True, "RED: 59 letters plus one non-BMP character rejected");
        }

        [Test]
        [Description("US3-AC8: blank after trim is rejected")]
        public void Validate_BlankAfterTrim_IsRejected()
        {
            Assert.That(CompanyDisplayName.Validate(" \t  ").IsAccepted, Is.False, "RED: blank name accepted");
        }

        [Test]
        [Description("FR-002: trim spaces and tabs")]
        public void Validate_PaddedName_IsTrimmed()
        {
            FieldCheck<string> result = CompanyDisplayName.Validate("\t Alder Workshop \t");

            Assert.That(result.IsAccepted, Is.True, "RED: padded name rejected");
            Assert.That(result.Value, Is.EqualTo("Alder Workshop"), "RED: name not trimmed");
        }

        [Test]
        [Description("FR-002: a control character is not printable")]
        public void Validate_ControlCharacter_IsRejected()
        {
            Assert.That(CompanyDisplayName.Validate("Alder\u0007Workshop").IsAccepted, Is.False, "RED: control character accepted");
        }
    }
}
