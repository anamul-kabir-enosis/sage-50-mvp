using System;
using System.Collections.Concurrent;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Threading;

namespace Workshop.Acceptance.Startup
{
    /// <summary>Captures OutputDebugString text of other processes through the DBWIN_BUFFER protocol.</summary>
    internal sealed class DebugOutputListener : IDisposable
    {
        private readonly EventWaitHandle _bufferReady;
        private readonly EventWaitHandle _dataReady;
        private readonly MemoryMappedFile _file;
        private readonly MemoryMappedViewAccessor _view;
        private readonly Thread _thread;
        private volatile bool _stop;
        private readonly ConcurrentQueue<Tuple<int, string>> _messages = new ConcurrentQueue<Tuple<int, string>>();

        internal DebugOutputListener()
        {
            _bufferReady = new EventWaitHandle(false, EventResetMode.AutoReset, "DBWIN_BUFFER_READY");
            _dataReady = new EventWaitHandle(false, EventResetMode.AutoReset, "DBWIN_DATA_READY");
            _file = MemoryMappedFile.CreateOrOpen("DBWIN_BUFFER", 4096);
            _view = _file.CreateViewAccessor(0, 4096);
            _thread = new Thread(Pump) { IsBackground = true };
            _thread.Start();
        }

        internal bool Contains(int processId, string text)
        {
            foreach (var m in _messages)
            {
                if (m.Item1 == processId && m.Item2.Contains(text))
                {
                    return true;
                }
            }
            return false;
        }

        internal bool WaitFor(int processId, string text, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (Contains(processId, text))
                {
                    return true;
                }
                Thread.Sleep(50);
            }
            return false;
        }

        private void Pump()
        {
            var bytes = new byte[4092];
            while (!_stop)
            {
                _bufferReady.Set();
                if (!_dataReady.WaitOne(200))
                {
                    continue;
                }
                int pid = _view.ReadInt32(0);
                _view.ReadArray(4, bytes, 0, bytes.Length);
                int length = Array.IndexOf(bytes, (byte)0);
                _messages.Enqueue(Tuple.Create(pid, Encoding.Default.GetString(bytes, 0, length < 0 ? bytes.Length : length)));
            }
        }

        public void Dispose()
        {
            _stop = true;
            _thread.Join(1000);
            _view.Dispose();
            _file.Dispose();
            _bufferReady.Dispose();
            _dataReady.Dispose();
        }
    }
}
