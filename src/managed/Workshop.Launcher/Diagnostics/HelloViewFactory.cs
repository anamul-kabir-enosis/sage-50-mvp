#if DEBUG
using System;
using System.Windows.Forms;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher.Diagnostics
{
    /// <summary>Debug-only factory for the Hello view; honours the view.hello_open_failure fault point.</summary>
    internal sealed class HelloViewFactory : IViewFactory
    {
#if WSA_TEST_HOOKS
        private readonly FaultPoints _faults;
#endif
        private readonly IInteropLog _log;

#if WSA_TEST_HOOKS
        internal HelloViewFactory(FaultPoints faults, IInteropLog log)
        {
            _faults = faults;
            _log = log;
        }
#else
        internal HelloViewFactory(IInteropLog log)
        {
            _log = log;
        }
#endif

        public IManagedView Create(ViewId id, ViewArguments args, INativeTaskInvoker native)
        {
            _log.Info("[trace] CP07 HelloViewFactory.Create");
            bool openFailure = false;
#if WSA_TEST_HOOKS
            openFailure = _faults != null && _faults.Has("view.hello_open_failure");
#endif
            if (id != ViewId.Hello || openFailure)
            {
                throw new InteropException(ErrorCodes.ViewOpenFailed, "The Hello view could not be opened.");
            }
            return new HelloView(new HelloForm(native, _log));
        }

        private sealed class HelloView : IManagedView
        {
            private readonly HelloForm _form;

            internal HelloView(HelloForm form)
            {
                _form = form;
            }

            public event EventHandler Closed
            {
                add { _form.FormClosed += (sender, args) => value(this, EventArgs.Empty); }
                remove { }
            }

            public void Show(IntPtr ownerFrame)
            {
                _form.Show(new Owner(ownerFrame));
            }

            public void Activate()
            {
                if (_form.WindowState == FormWindowState.Minimized)
                {
                    _form.WindowState = FormWindowState.Normal;
                }
                _form.Activate();
                // The menu that chose the command gives activation back to the main frame after this call returns; activate again once it is gone.
                var timer = new Timer { Interval = 400 };
                timer.Tick += (sender, args) =>
                {
                    timer.Dispose();
                    if (!_form.IsDisposed)
                    {
                        _form.Activate();
                    }
                };
                timer.Start();
            }

            public void Close()
            {
                _form.Close();
            }
        }

        private sealed class Owner : IWin32Window
        {
            internal Owner(IntPtr handle)
            {
                Handle = handle;
            }

            public IntPtr Handle { get; }
        }
    }
}
#endif
