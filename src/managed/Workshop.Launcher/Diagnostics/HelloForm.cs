#if DEBUG
using System;
using System.Drawing;
using System.Windows.Forms;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher.Diagnostics
{
    /// <summary>Debug-only Hello form: proves native-to-managed navigation, keyboard handling and the managed-to-native callback.</summary>
    internal sealed class HelloForm : Form
    {
        private readonly INativeTaskInvoker _native;
        private readonly IInteropLog _log;
        private readonly Button _nativeCallbackButton;
        private readonly Button _closeButton;

        internal HelloForm(INativeTaskInvoker native, IInteropLog log)
        {
            _native = native;
            _log = log;

            Name = "HelloForm";
            Text = "Hello";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(320, 120);

            _nativeCallbackButton = new Button
            {
                Name = "HelloForm_NativeCallbackButton",
                Text = "Call native",
                Location = new Point(20, 20),
                Size = new Size(280, 32),
                TabIndex = 0,
            };
            _nativeCallbackButton.Click += OnNativeCallbackClick;

            _closeButton = new Button
            {
                Name = "HelloForm_CloseButton",
                Text = "Close",
                Location = new Point(20, 68),
                Size = new Size(280, 32),
                TabIndex = 3,
            };
            _closeButton.Click += (sender, args) => Close();

            Controls.Add(_nativeCallbackButton);
            Controls.Add(_closeButton);
            AcceptButton = _nativeCallbackButton;
            CancelButton = _closeButton;
        }

        private void OnNativeCallbackClick(object sender, EventArgs e)
        {
            _log.Info("[trace] CP08 HelloForm native-callback click");
            try
            {
                _native.Run(new TaskRequest(TaskId.ShowMessage, Guid.Empty, null));
            }
            catch (Exception ex)
            {
                _log.Error("native callback failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
#endif
