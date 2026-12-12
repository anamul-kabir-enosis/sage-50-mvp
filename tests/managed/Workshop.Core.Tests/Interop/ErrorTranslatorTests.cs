using NUnit.Framework;
using Workshop.Contracts.Interop;

namespace Workshop.Core.Tests.Interop
{
    [TestFixture]
    [Category("Unit")]
    public class ErrorTranslatorTests
    {
        [Test]
        [Description("US3-AC3")]
        public void RoundTrip_Codes0_1001_2002_KeepCodeAndMessage()
        {
            var cases = new[]
            {
                new { Code = 0, Message = "Completed" },
                new { Code = 1001, Message = "Injected native failure" },
                new { Code = 2002, Message = "Raise error requested" },
            };

            foreach (var c in cases)
            {
                ErrorResult fromNative = ErrorTranslator.FromNative(c.Code, c.Message);
                Assert.That(fromNative.Code, Is.EqualTo(c.Code), "RED: code " + c.Code + " changed by FromNative");
                Assert.That(fromNative.Message, Is.EqualTo(c.Message), "RED: message of code " + c.Code + " changed by FromNative");

                if (c.Code == 0)
                {
                    continue;
                }

                InteropException exception = ErrorTranslator.ToException(fromNative);
                Assert.That(exception.Code, Is.EqualTo(c.Code));
                Assert.That(exception.Message, Is.EqualTo(c.Message));

                ErrorResult back = ErrorTranslator.FromException(exception);
                Assert.That(back.Code, Is.EqualTo(c.Code), "RED: code " + c.Code + " lost on the way back");
                Assert.That(back.Message, Is.EqualTo(c.Message), "RED: message of code " + c.Code + " lost on the way back");
            }
        }

        [TestCase(3003, "Unknown but valid")]
        [TestCase(1001, "")]
        [TestCase(2002, "Zahlung — fällig")]
        [TestCase(2002, "line one\r\nline \"two\"")]
        [Description("US3-AC5")]
        public void RoundTrip_OutOfSetCodesAndUnusualMessages_AreUnchanged(int code, string message)
        {
            ErrorResult fromNative = ErrorTranslator.FromNative(code, message);
            InteropException exception = ErrorTranslator.ToException(fromNative);
            ErrorResult back = ErrorTranslator.FromException(exception);

            Assert.That(back.Code, Is.EqualTo(code), "RED: code " + code + " changed on the round trip");
            Assert.That(back.Message, Is.EqualTo(message), "RED: message of code " + code + " changed on the round trip");
        }

        [Test]
        [Description("US3-AC5")]
        public void FromNative_NullMessageAndOverlongMessage_EmptyAndCutAt1024()
        {
            Assert.That(ErrorTranslator.FromNative(1001, null).Message, Is.EqualTo(string.Empty), "RED: null message is not empty");
            ErrorResult cut = ErrorTranslator.FromNative(3003, new string('x', 1025));
            Assert.That(cut.Message, Has.Length.EqualTo(1024), "RED: a 1025-character message is not cut to 1024");
            Assert.That(cut.Code, Is.EqualTo(3003));
        }

        [Test]
        [Description("US3-AC4")]
        public void FromException_UnexpectedException_Is9000WithGenericMessage()
        {
            ErrorResult result = ErrorTranslator.FromException(new System.InvalidOperationException("secret detail"));

            Assert.That(result.Code, Is.EqualTo(9000), "RED: an unexpected exception is not code 9000");
            Assert.That(result.Message, Is.EqualTo("An unexpected error occurred."), "RED: the generic message is not used");
        }

        [Test]
        [Description("US3-AC3")]
        public void ToException_CodeZero_NeverRaises()
        {
            Assert.That(ErrorTranslator.ToException(ErrorTranslator.FromNative(0, "Completed")), Is.Null, "RED: code 0 produced an exception");
        }
    }
}
