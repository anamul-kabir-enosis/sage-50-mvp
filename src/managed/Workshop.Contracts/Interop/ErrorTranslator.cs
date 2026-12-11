using System;

namespace Workshop.Contracts.Interop
{
    /// <summary>Translates error results and exceptions across the native/managed boundary.</summary>
    public static class ErrorTranslator
    {
        public static ErrorResult FromNative(int code, string message)
        {
            throw new NotImplementedException();
        }

        public static InteropException ToException(ErrorResult r)
        {
            throw new NotImplementedException();
        }

        public static ErrorResult FromException(Exception e)
        {
            throw new NotImplementedException();
        }
    }
}
