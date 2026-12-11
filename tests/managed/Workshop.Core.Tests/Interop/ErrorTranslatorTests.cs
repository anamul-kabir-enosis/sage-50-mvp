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
    }
}
