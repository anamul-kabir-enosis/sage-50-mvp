using FlaUI.Core.AutomationElements;

namespace Workshop.Acceptance.Harness
{
    /// <summary>The Hello diagnostic form (Debug builds only).</summary>
    public sealed class HelloFormPage : ManagedForm
    {
        /// <summary>Identifier of the form.</summary>
        public const string FormId = "HelloForm";

        /// <summary>Identifier of the native-callback button.</summary>
        public const string NativeCallbackButtonId = "HelloForm_NativeCallbackButton";

        /// <summary>Identifier of the raise-error button.</summary>
        public const string RaiseErrorButtonId = "HelloForm_RaiseErrorButton";

        /// <summary>Identifier of the raise-unexpected button.</summary>
        public const string RaiseUnexpectedButtonId = "HelloForm_RaiseUnexpectedButton";

        /// <summary>Identifier of the close button.</summary>
        public const string CloseButtonId = "HelloForm_CloseButton";

        internal HelloFormPage(AppSession session, AutomationElement root)
            : base(session, root)
        {
        }
    }
}
