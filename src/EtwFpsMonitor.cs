using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Snapshot of real measured frame rate statistics for the target game process.
    /// </summary>
    public sealed class FpsMetrics
    {
        public double CurrentFps { get; internal set; }
        public double FrameTimeMs { get; internal set; }
        public double OnePercentLowFps { get; internal set; }
        public bool HasRecentFrames { get; internal set; }
        public bool IsEtwActive { get; internal set; }
        public string ErrorMessage { get; internal set; }
    }

    /// <summary>
    /// Pure sliding-window frame timestamp calculator (average FPS, frame time ms, and 1% low FPS).
    /// Separated from ETW native handles for deterministic unit testing.
    /// </summary>
    public sealed class FpsFrameTracker
    {
        private readonly object _lock = new object();
        private readonly long _frequency;
        private readonly double _windowSeconds;
        private readonly double _staleSeconds;
        private readonly Queue<long> _timestamps = new Queue<long>(512);
        private readonly List<double> _deltasScratch = new List<double>(512);
        private long _lastTimestamp;
        private bool _seenEvent42;

        public FpsFrameTracker()
            : this(Stopwatch.Frequency, 1.0, 1.5)
        {
        }

        internal FpsFrameTracker(long frequency, double windowSeconds, double staleSeconds)
        {
            _frequency = frequency > 0 ? frequency : 10000000L;
            _windowSeconds = windowSeconds > 0.1 ? windowSeconds : 1.0;
            _staleSeconds = staleSeconds > 0.2 ? staleSeconds : 1.5;
        }

        public void Reset()
        {
            lock (_lock)
            {
                _timestamps.Clear();
                _lastTimestamp = 0;
                _seenEvent42 = false;
            }
        }

        /// <summary>
        /// Records a DXGI Present event while preventing duplicate counting if both Present_Start (42)
        /// and PresentMultiplaneOverlay_Start (54) are emitted.
        /// </summary>
        public void RecordDxgiEvent(ushort eventId, long qpcTimestamp)
        {
            if (eventId != 42 && eventId != 54)
                return;

            lock (_lock)
            {
                if (eventId == 42)
                {
                    _seenEvent42 = true;
                }
                else if (_seenEvent42)
                {
                    return;
                }

                RecordTimestampLocked(qpcTimestamp);
            }
        }

        public void RecordFrame(long qpcTimestamp)
        {
            lock (_lock)
            {
                RecordTimestampLocked(qpcTimestamp);
            }
        }

        private void RecordTimestampLocked(long qpcTimestamp)
        {
            if (qpcTimestamp <= 0)
                return;

            // Ignore out-of-order or sub-0.05ms duplicate bursts
            long minDelta = Math.Max(1L, _frequency / 20000L);
            if (_lastTimestamp > 0 && qpcTimestamp < _lastTimestamp + minDelta)
                return;

            _timestamps.Enqueue(qpcTimestamp);
            _lastTimestamp = qpcTimestamp;

            long cutoff = qpcTimestamp - (long)(_frequency * (_windowSeconds * 1.5));
            while (_timestamps.Count > 2048 || (_timestamps.Count > 2 && _timestamps.Peek() < cutoff))
            {
                _timestamps.Dequeue();
            }
        }

        public FpsMetrics GetMetrics(long nowQpc)
        {
            var metrics = new FpsMetrics();
            lock (_lock)
            {
                if (_timestamps.Count < 2 || _lastTimestamp <= 0)
                    return metrics;

                double ageSec = (double)(nowQpc - _lastTimestamp) / (double)_frequency;
                if (ageSec > _staleSeconds)
                    return metrics;

                long windowTicks = (long)(_frequency * _windowSeconds);
                long windowStart = nowQpc - windowTicks;

                long[] arr = _timestamps.ToArray();
                int firstIdx = 0;
                while (firstIdx < arr.Length && arr[firstIdx] < windowStart)
                    firstIdx++;

                // Include one preceding frame if available so interval spans cleanly
                if (firstIdx > 0)
                    firstIdx--;

                int count = arr.Length - firstIdx;
                if (count < 2)
                    return metrics;

                double spanSec = (double)(arr[arr.Length - 1] - arr[firstIdx]) / (double)_frequency;
                if (spanSec <= 0.0001)
                    return metrics;

                int intervals = count - 1;
                double avgFps = intervals / spanSec;
                double avgFrameMs = (spanSec * 1000.0) / intervals;

                _deltasScratch.Clear();
                for (int i = firstIdx + 1; i < arr.Length; i++)
                {
                    double dtMs = (double)(arr[i] - arr[i - 1]) * 1000.0 / (double)_frequency;
                    if (dtMs > 0.01 && dtMs < 5000.0)
                        _deltasScratch.Add(dtMs);
                }

                double onePctLow = avgFps;
                if (_deltasScratch.Count >= 4)
                {
                    _deltasScratch.Sort(); // ascending ms; slowest frames are at the end
                    int tailCount = Math.Max(1, (int)Math.Ceiling(_deltasScratch.Count * 0.01));
                    double sumSlowMs = 0.0;
                    for (int i = _deltasScratch.Count - tailCount; i < _deltasScratch.Count; i++)
                        sumSlowMs += _deltasScratch[i];
                    double avgSlowMs = sumSlowMs / tailCount;
                    if (avgSlowMs > 0.01)
                        onePctLow = 1000.0 / avgSlowMs;
                }

                metrics.HasRecentFrames = true;
                metrics.CurrentFps = avgFps;
                metrics.FrameTimeMs = avgFrameMs;
                metrics.OnePercentLowFps = onePctLow;
                return metrics;
            }
        }
    }

    /// <summary>
    /// Zero-injection real-time FPS monitor using Windows ETW (Microsoft-Windows-DXGI Present events),
    /// the same OS-level mechanism used by PresentMon and FrameView. Requires Administrator privileges.
    /// </summary>
    public sealed class EtwFpsMonitor : IDisposable
    {
        private const string SessionName = "PetitPlanetFpsUnlocker_DXGI_ETW";
        private static readonly Guid DxgiProviderGuid = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9");

        private const uint WNODE_FLAG_TRACED_GUID = 0x00020000;
        private const uint EVENT_TRACE_REAL_TIME_MODE = 0x00000100;
        private const uint EVENT_TRACE_CONTROL_STOP = 1;
        private const uint EVENT_CONTROL_CODE_ENABLE_PROVIDER = 1;
        private const uint PROCESS_TRACE_MODE_REAL_TIME = 0x00000100;
        private const uint PROCESS_TRACE_MODE_EVENT_RECORD = 0x10000000;
        private const ulong DXGI_KEYWORD_EVENTS = 0x02;
        private const byte TRACE_LEVEL_VERBOSE = 5;
        private const ulong INVALID_PROCESSTRACE_HANDLE = 0xFFFFFFFFFFFFFFFFUL;

        // Exact x64 Win32 struct sizes/offsets
        private const int EventTracePropertiesSize = 120;
        private const int SessionNameBufferBytes = 512;
        private const int EventTraceLogfileSizeX64 = 448;
        private const int LogfileOffsetLoggerName = 8;
        private const int LogfileOffsetProcessTraceMode = 28;
        private const int LogfileOffsetEventRecordCallback = 424;

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate void EventRecordCallback(IntPtr eventRecord);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern uint StartTraceW(out ulong sessionHandle, string sessionName, IntPtr properties);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ControlTraceW(ulong sessionHandle, string sessionName, IntPtr properties, uint controlCode);

        [DllImport("advapi32.dll")]
        private static extern uint EnableTraceEx2(
            ulong traceHandle,
            ref Guid providerId,
            uint controlCode,
            byte level,
            ulong matchAnyKeyword,
            ulong matchAllKeyword,
            uint timeout,
            IntPtr enableParameters);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern ulong OpenTraceW(IntPtr logfile);

        [DllImport("advapi32.dll")]
        private static extern uint ProcessTrace(
            ulong[] handleArray,
            uint handleCount,
            IntPtr startTime,
            IntPtr endTime);

        [DllImport("advapi32.dll")]
        private static extern uint CloseTrace(ulong traceHandle);

        private readonly object _lifecycleLock = new object();
        private readonly FpsFrameTracker _tracker = new FpsFrameTracker();
        private EventRecordCallback _pinnedCallback;

        private ulong _sessionHandle;
        private ulong _traceHandle = INVALID_PROCESSTRACE_HANDLE;
        private Thread _workerThread;
        private int _targetPid;
        private volatile bool _isRunning;
        private volatile bool _isDisposed;
        private string _lastError;

        public uint TargetProcessId
        {
            get { return (uint)Thread.VolatileRead(ref _targetPid); }
            set
            {
                int next = unchecked((int)value);
                int prev = Interlocked.Exchange(ref _targetPid, next);
                if (prev != next)
                    _tracker.Reset();
            }
        }

        public bool IsActive
        {
            get { return _isRunning; }
        }

        public bool Start()
        {
            lock (_lifecycleLock)
            {
                if (_isDisposed)
                    return false;
                if (_isRunning)
                    return true;

                _lastError = null;
                _tracker.Reset();

                // Clean up handles left behind by a session whose ProcessTrace loop ended on its own
                // (e.g. the provider stopped delivering events). Without this, re-enabling the overlay
                // would leak the old trace handle and overwrite the session handle.
                Thread staleWorker = _workerThread;
                if (_traceHandle != INVALID_PROCESSTRACE_HANDLE && _traceHandle != 0)
                {
                    try { CloseTrace(_traceHandle); } catch { }
                    _traceHandle = INVALID_PROCESSTRACE_HANDLE;
                }
                StopSessionLocked();

                // Stop any leftover session from a previous crash
                StopSessionByName();

                IntPtr props = AllocTraceProperties();
                try
                {
                    uint status = StartTraceW(out _sessionHandle, SessionName, props);
                    if (status != 0)
                    {
                        _sessionHandle = 0;
                        _lastError = string.Format("ETW StartTrace failed (error {0})", status);
                        DiagLogger.LogWarning("ETW", _lastError);
                        return false;
                    }

                    Guid provider = DxgiProviderGuid;
                    status = EnableTraceEx2(
                        _sessionHandle,
                        ref provider,
                        EVENT_CONTROL_CODE_ENABLE_PROVIDER,
                        TRACE_LEVEL_VERBOSE,
                        DXGI_KEYWORD_EVENTS,
                        0,
                        0,
                        IntPtr.Zero);

                    if (status != 0)
                    {
                        _lastError = string.Format("ETW EnableTraceEx2 failed (error {0})", status);
                        DiagLogger.LogWarning("ETW", _lastError);
                        StopSessionLocked();
                        return false;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(props);
                }

                _pinnedCallback = new EventRecordCallback(OnEventRecord);
                IntPtr logfile = Marshal.AllocHGlobal(EventTraceLogfileSizeX64);
                IntPtr namePtr = Marshal.StringToHGlobalUni(SessionName);
                try
                {
                    ZeroMemory(logfile, EventTraceLogfileSizeX64);
                    Marshal.WriteIntPtr(logfile, LogfileOffsetLoggerName, namePtr);
                    Marshal.WriteInt32(logfile, LogfileOffsetProcessTraceMode, unchecked((int)(PROCESS_TRACE_MODE_REAL_TIME | PROCESS_TRACE_MODE_EVENT_RECORD)));
                    Marshal.WriteIntPtr(logfile, LogfileOffsetEventRecordCallback, Marshal.GetFunctionPointerForDelegate(_pinnedCallback));

                    _traceHandle = OpenTraceW(logfile);
                }
                finally
                {
                    Marshal.FreeHGlobal(namePtr);
                    Marshal.FreeHGlobal(logfile);
                }

                if (_traceHandle == INVALID_PROCESSTRACE_HANDLE || _traceHandle == 0)
                {
                    int err = Marshal.GetLastWin32Error();
                    _traceHandle = INVALID_PROCESSTRACE_HANDLE;
                    _lastError = string.Format("ETW OpenTrace failed (error {0})", err);
                    DiagLogger.LogWarning("ETW", _lastError);
                    StopSessionLocked();
                    return false;
                }

                if (staleWorker != null && staleWorker != Thread.CurrentThread && staleWorker.IsAlive)
                {
                    try { staleWorker.Join(1500); } catch { }
                }

                _isRunning = true;
                ulong handleCopy = _traceHandle;
                _workerThread = new Thread(delegate() { ProcessLoop(handleCopy); })
                {
                    IsBackground = true,
                    Name = "EtwDxgiFpsWorker"
                };
                _workerThread.Start();
                DiagLogger.LogInfo("ETW", "Real-time DXGI ETW FPS monitor started.");
                return true;
            }
        }

        public void Stop()
        {
            Thread threadToJoin = null;
            lock (_lifecycleLock)
            {
                if (!_isRunning && _sessionHandle == 0 && _traceHandle == INVALID_PROCESSTRACE_HANDLE)
                    return;

                _isRunning = false;
                StopSessionLocked();

                if (_traceHandle != INVALID_PROCESSTRACE_HANDLE && _traceHandle != 0)
                {
                    try { CloseTrace(_traceHandle); } catch { }
                    _traceHandle = INVALID_PROCESSTRACE_HANDLE;
                }

                threadToJoin = _workerThread;
                _workerThread = null;
            }

            if (threadToJoin != null && threadToJoin.IsAlive && threadToJoin != Thread.CurrentThread)
            {
                try { threadToJoin.Join(1500); } catch { }
            }

            _tracker.Reset();
        }

        public FpsMetrics GetCurrentMetrics()
        {
            FpsMetrics m = _tracker.GetMetrics(Stopwatch.GetTimestamp());
            m.IsEtwActive = _isRunning;
            m.ErrorMessage = _lastError;
            return m;
        }

        private void ProcessLoop(ulong traceHandle)
        {
            try
            {
                ulong[] handles = new ulong[] { traceHandle };
                ProcessTrace(handles, 1, IntPtr.Zero, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("ETW", "ProcessTrace", ex);
            }
            finally
            {
                // Only the worker that still owns the current trace handle may flip the flag;
                // a stale loop winding down after Start() replaced its handle must not clobber it.
                if (_traceHandle == traceHandle)
                    _isRunning = false;
            }
        }

        private void OnEventRecord(IntPtr eventRecordPtr)
        {
            if (eventRecordPtr == IntPtr.Zero || !_isRunning)
                return;

            int wantedPid = Thread.VolatileRead(ref _targetPid);
            if (wantedPid <= 0)
                return;

            // EVENT_RECORD -> EVENT_HEADER offsets (x64):
            // +12: uint ProcessId
            // +16: long TimeStamp (QPC because ClientContext = 1)
            // +40: ushort EventDescriptor.Id
            int pid = Marshal.ReadInt32(eventRecordPtr, 12);
            if (pid != wantedPid)
                return;

            ushort eventId = unchecked((ushort)Marshal.ReadInt16(eventRecordPtr, 40));
            if (eventId == 42 || eventId == 54)
            {
                long ts = Marshal.ReadInt64(eventRecordPtr, 16);
                _tracker.RecordDxgiEvent(eventId, ts);
            }
        }

        private void StopSessionLocked()
        {
            if (_sessionHandle != 0)
            {
                IntPtr props = AllocTraceProperties();
                try
                {
                    ControlTraceW(_sessionHandle, SessionName, props, EVENT_TRACE_CONTROL_STOP);
                }
                catch
                {
                }
                finally
                {
                    Marshal.FreeHGlobal(props);
                }
                _sessionHandle = 0;
            }
        }

        private static void StopSessionByName()
        {
            IntPtr props = AllocTraceProperties();
            try
            {
                ControlTraceW(0, SessionName, props, EVENT_TRACE_CONTROL_STOP);
            }
            catch
            {
            }
            finally
            {
                Marshal.FreeHGlobal(props);
            }
        }

        private static IntPtr AllocTraceProperties()
        {
            int totalSize = EventTracePropertiesSize + SessionNameBufferBytes;
            IntPtr ptr = Marshal.AllocHGlobal(totalSize);
            ZeroMemory(ptr, totalSize);

            // WNODE_HEADER
            Marshal.WriteInt32(ptr, 0, totalSize);                              // Wnode.BufferSize
            Marshal.WriteInt32(ptr, 40, 1);                                     // Wnode.ClientContext = QPC (1)
            Marshal.WriteInt32(ptr, 44, unchecked((int)WNODE_FLAG_TRACED_GUID));// Wnode.Flags

            // EVENT_TRACE_PROPERTIES
            Marshal.WriteInt32(ptr, 48, 64);                                    // BufferSize = 64 KB
            Marshal.WriteInt32(ptr, 52, 4);                                     // MinimumBuffers
            Marshal.WriteInt32(ptr, 56, 64);                                    // MaximumBuffers
            Marshal.WriteInt32(ptr, 64, unchecked((int)EVENT_TRACE_REAL_TIME_MODE)); // LogFileMode
            Marshal.WriteInt32(ptr, 68, 1);                                     // FlushTimer = 1 sec
            Marshal.WriteInt32(ptr, 112, 0);                                    // LogFileNameOffset = 0
            Marshal.WriteInt32(ptr, 116, EventTracePropertiesSize);             // LoggerNameOffset = 120

            byte[] nameBytes = Encoding.Unicode.GetBytes(SessionName + "\0");
            Marshal.Copy(nameBytes, 0, new IntPtr(ptr.ToInt64() + EventTracePropertiesSize), Math.Min(nameBytes.Length, SessionNameBufferBytes - 2));
            return ptr;
        }

        private static void ZeroMemory(IntPtr ptr, int byteCount)
        {
            byte[] zeros = new byte[byteCount];
            Marshal.Copy(zeros, 0, ptr, byteCount);
        }

        public void Dispose()
        {
            _isDisposed = true;
            Stop();
        }
    }
}
