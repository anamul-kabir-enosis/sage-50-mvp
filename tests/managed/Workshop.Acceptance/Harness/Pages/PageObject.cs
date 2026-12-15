using System;
using System.Linq;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;

namespace Workshop.Acceptance.Harness
{
    /// <summary>A window or control tree of one application instance.</summary>
    public abstract class PageObject
    {
        internal PageObject(AppSession session, AutomationElement root)
        {
            Session = session;
            Root = root;
        }

        /// <summary>The instance this page belongs to.</summary>
        protected internal AppSession Session { get; }

        /// <summary>The root element of this page.</summary>
        protected internal AutomationElement Root { get; }

        /// <summary>Waits for the native dialog of this instance with the given title.</summary>
        public NativeDialog WaitForNativeDialog(string title)
        {
            var dialog = Session.WaitFor(
                () => Session.Windows().FirstOrDefault(w => w.Properties.ClassName.ValueOrDefault == "#32770"
                    && w.Properties.Name.ValueOrDefault == title),
                "native dialog '" + title + "'");
            return new NativeDialog(Session, dialog);
        }

        /// <summary>Waits for the WinForms form of this instance with the given Name.</summary>
        internal ManagedForm WaitForManagedForm(string formName)
        {
            var form = Session.WaitFor(
                () => Session.Windows().FirstOrDefault(w => w.Properties.AutomationId.ValueOrDefault == formName),
                "form '" + formName + "'");
            return new ManagedForm(Session, form);
        }

        /// <summary>Waits for an element below the root of this page.</summary>
        protected internal AutomationElement WaitForElement(Func<ConditionFactory, ConditionBase> condition, string what)
        {
            return Session.WaitFor(() => Root.FindFirstDescendant(condition), what);
        }
    }
}
