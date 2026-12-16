using NUnit.Framework;
using Workshop.Core.Company;

namespace Workshop.Core.Tests.Company
{
    [TestFixture]
    [Category("Unit")]
    public class CompanyCodeTests
    {
        [Test]
        [Description("US3-AC6")]
        public void Validate_ThreeCharacters_IsAccepted()
        {
            Assert.That(CompanyCode.Validate("Abc").IsAccepted, Is.True, "RED: three characters rejected");
        }

        [Test]
        [Description("US3-AC7")]
        public void Validate_SixteenCharacters_IsAccepted()
        {
            Assert.That(CompanyCode.Validate("A234567890123456").IsAccepted, Is.True, "RED: sixteen characters rejected");
        }

        [Test]
        [Description("US3-AC3")]
        public void Validate_SeventeenCharacters_IsRejected()
        {
            Assert.That(CompanyCode.Validate("A2345678901234567").IsAccepted, Is.False, "RED: seventeen characters accepted");
        }

        [Test]
        [Description("US3-AC13")]
        public void Validate_NonAsciiLetter_IsRejected()
        {
            Assert.That(CompanyCode.Validate("ÄLDER").IsAccepted, Is.False, "RED: non-ASCII letter accepted");
        }

        [Test]
        [Description("FR-001: two characters are below the minimum")]
        public void Validate_TwoCharacters_IsRejected()
        {
            Assert.That(CompanyCode.Validate("AB").IsAccepted, Is.False, "RED: two characters accepted");
        }

        [Test]
        [Description("FR-001: the first character must be a letter")]
        public void Validate_DigitLeadingCode_IsRejected()
        {
            Assert.That(CompanyCode.Validate("1ABC").IsAccepted, Is.False, "RED: digit-leading code accepted");
        }

        [Test]
        [Description("FR-001: only ASCII letters and digits are allowed")]
        public void Validate_HyphenInCode_IsRejected()
        {
            Assert.That(CompanyCode.Validate("AB-C").IsAccepted, Is.False, "RED: hyphen accepted");
        }

        [Test]
        [Description("FR-001: spaces and tabs are trimmed and letters upper-cased")]
        public void Validate_PaddedLowerCase_NormalisesToUpperCase()
        {
            FieldCheck<string> result = CompanyCode.Validate(" \talder\t ");

            Assert.That(result.IsAccepted, Is.True, "RED: padded lower-case code rejected");
            Assert.That(result.Value, Is.EqualTo("ALDER"), "RED: code not normalised");
        }
    }
}
