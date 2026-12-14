using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Workshop.Contracts.Interop;

namespace Workshop.Launcher
{
    /// <summary>Launcher log file: one UTF-8 line per event, flushed per line, with a debugger-output fallback.</summary>
    internal sealed class LauncherLog : IInteropLog, IDisposable
    {
        private readonly object _gate = new object();
        private StreamWriter _writer;

        [ThreadStatic]
        private static bool _inFirstChance;

        private LauncherLog(StreamWriter writer)
        {
            _writer = writer;
        }

        internal static LauncherLog Open(bool simulateFolderUnavailable)
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WorkshopAccounting", "logs");
            try
            {
#if WSA_TEST_HOOKS
                if (simulateFolderUnavailable)
                {
                    throw new IOException("simulated by fault point launcher.log_folder_unavailable");
                }
#endif
                Directory.CreateDirectory(folder);
                string name = "launcher-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                    + "-" + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + ".log";
                var stream = new FileStream(Path.Combine(folder, name), FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                return new LauncherLog(new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true });
            }
            catch (Exception e)
            {
                Debug.WriteLine("log folder unavailable: " + folder + ": " + e.Message);
                return new LauncherLog(null);
            }
        }

        internal void AttachFirstChanceLogging()
        {
            AppDomain.CurrentDomain.FirstChanceException += (sender, args) =>
            {
                if (_inFirstChance)
                {
                    return;
                }
                _inFirstChance = true;
                try
                {
                    Write("INFO", "first-chance " + args.Exception.GetType().Name + ": " + args.Exception.Message);
                }
                catch (Exception)
                {
                }
                finally
                {
                    _inFirstChance = false;
                }
            };
        }

        public void Info(string text)
        {
            Write("INFO", text);
        }

        public void Warn(string text)
        {
            Write("WARN", text);
        }

        public void Error(string text)
        {
            Write("ERROR", text);
        }

        private void Write(string level, string text)
        {
            string line = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) + " " + level + " "
                + (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            lock (_gate)
            {
                if (_writer == null)
                {
                    Debug.WriteLine(line);
                    return;
                }
                _writer.WriteLine(line);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_writer != null)
                {
                    _writer.Dispose();
                    _writer = null;
                }
            }
        }
    }
}
