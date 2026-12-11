using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>Translates error results and exceptions across the native/managed boundary.</summary>
    public static class ErrorTranslator
    {
        public static ErrorResult FromNative(int code, string message)
        {
            return new ErrorResult { Code = code, Message = Normalize(message) };
        }

        public static InteropException ToException(ErrorResult r)
        {
            if (r.Code == ErrorCodes.Success)
            {
                return null;
            }
            return new InteropException(r.Code, Normalize(r.Message));
        }

        public static ErrorResult FromException(Exception e)
        {
            InteropException interop = e as InteropException;
            if (interop != null)
            {
                return new ErrorResult { Code = interop.Code, Message = Normalize(interop.Message) };
            }
            return new ErrorResult { Code = ErrorCodes.Unexpected, Message = ErrorCodes.UnexpectedMessage };
        }

        private static string Normalize(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }
            return message.Length > ErrorCodes.MaxMessageLength ? message.Substring(0, ErrorCodes.MaxMessageLength) : message;
        }
    }
}
