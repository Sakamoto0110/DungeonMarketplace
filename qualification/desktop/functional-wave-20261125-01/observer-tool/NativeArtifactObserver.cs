using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace FreshDemoJudge
{
    // Passive external observer. It does not launch, activate, move or close a window.
    public sealed class NativeArtifactObserver : IDisposable
    {
        private readonly HashSet<string> paths;
        private readonly Thread thread;
        private readonly ManualResetEventSlim ready = new ManualResetEventSlim(false);
        private readonly object gate = new object();
        private readonly List<WindowEvent> events = new List<WindowEvent>();
        private readonly List<ProcessIdentity> identities = new List<ProcessIdentity>();
        private readonly Native.WinEventDelegate callback;
        private readonly DateTimeOffset started = DateTimeOffset.UtcNow;
        private volatile bool stop;
        private int maximumWindows;
        private int sampleCount;
        private int resolutionFailures;
        private int hookError;
        private bool hooked;
        private bool physicalCoordinates;
        private IntPtr targetMonitor;
        private Native.MonitorInfo targetMonitorInfo;
        private WindowSample[] lastWindows = new WindowSample[0];

        public NativeArtifactObserver(string[] executablePaths)
        {
            if (executablePaths == null || executablePaths.Length == 0)
                throw new ArgumentException("At least one exact executable path is required.");
            paths = new HashSet<string>(executablePaths.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase);
            callback = OnWindowEvent;
            thread = new Thread(Observe) { IsBackground = true, Name = "Fresh demo independent native observer" };
            thread.Start();
            if (!ready.Wait(TimeSpan.FromSeconds(5)))
            {
                stop = true;
                throw new TimeoutException("Native observer initialization timed out.");
            }
            if (!hooked)
            {
                stop = true;
                thread.Join(TimeSpan.FromSeconds(3));
                throw new Win32Exception(hookError, "Native SHOW hook was not installed.");
            }
        }

        public ObserverSnapshot Snapshot()
        {
            lock (gate)
            {
                return new ObserverSnapshot
                {
                    StartedUtc = started,
                    ObservedUtc = DateTimeOffset.UtcNow,
                    ObserverPid = Process.GetCurrentProcess().Id,
                    ExactExecutablePaths = paths.ToArray(),
                    HookInstalled = hooked,
                    PerMonitorV2ThreadContext = physicalCoordinates,
                    TargetAnchorX = 2700,
                    TargetAnchorY = -200,
                    TargetMonitorHandle = targetMonitor.ToInt64(),
                    TargetMonitorRead = targetMonitorInfo.Size != 0,
                    TargetMonitorBounds = Bounds(targetMonitorInfo.Monitor),
                    TargetWorkArea = Bounds(targetMonitorInfo.Work),
                    SamplingIntervalMs = 20,
                    SampleCount = sampleCount,
                    MaximumVisiblePrimaryWindows = maximumWindows,
                    CurrentVisiblePrimaryWindows = lastWindows.ToArray(),
                    ProcessIdentities = identities.ToArray(),
                    WindowEvents = events.ToArray(),
                    IdentityResolutionFailures = resolutionFailures,
                    Scope = "External native SHOW/HIDE/DESTROY hook plus 20 ms enumeration; exact executable path filter; no input or window mutation"
                };
            }
        }

        private void Observe()
        {
            IntPtr previousDpi = Native.SetThreadDpiAwarenessContext(new IntPtr(-4));
            physicalCoordinates = previousDpi != IntPtr.Zero;
            targetMonitor = Native.MonitorFromPoint(new Native.Point { X = 2700, Y = -200 }, 2);
            var monitorInfo = new Native.MonitorInfo { Size = Marshal.SizeOf(typeof(Native.MonitorInfo)) };
            if (Native.GetMonitorInfo(targetMonitor, ref monitorInfo)) targetMonitorInfo = monitorInfo;
            IntPtr hook = Native.SetWinEventHook(0x8001, 0x8003, IntPtr.Zero, callback, 0, 0, 0x0002);
            hooked = hook != IntPtr.Zero;
            hookError = hooked ? 0 : Marshal.GetLastWin32Error();
            ready.Set();
            try
            {
                if (!hooked) return;
                while (!stop)
                {
                    Native.Message message;
                    while (Native.PeekMessage(out message, IntPtr.Zero, 0, 0, 1))
                    {
                        Native.TranslateMessage(ref message);
                        Native.DispatchMessage(ref message);
                    }
                    SampleWindows();
                    Thread.Sleep(20);
                }
                SampleWindows();
            }
            finally
            {
                if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
                if (previousDpi != IntPtr.Zero) Native.SetThreadDpiAwarenessContext(previousDpi);
            }
        }

        private ProcessIdentity Resolve(uint pid)
        {
            try
            {
                using (Process process = Process.GetProcessById((int)pid))
                {
                    string path = process.MainModule.FileName;
                    if (!paths.Contains(Path.GetFullPath(path))) return null;
                    DateTime start = process.StartTime.ToUniversalTime();
                    var identity = new ProcessIdentity { Pid = (int)pid, Executable = path, StartUtc = start };
                    lock (gate)
                    {
                        if (!identities.Any(item => item.Pid == identity.Pid && item.StartUtc == identity.StartUtc))
                            identities.Add(identity);
                    }
                    return identity;
                }
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            catch (Win32Exception) { lock (gate) resolutionFailures++; }
            return null;
        }

        private void OnWindowEvent(IntPtr hook, uint eventId, IntPtr hwnd, int objectId, int childId, uint eventThread, uint eventTime)
        {
            if (hwnd == IntPtr.Zero || objectId != 0 || childId != 0) return;
            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            ProcessIdentity identity = Resolve(pid);
            if (identity == null) return;
            bool root = Native.GetAncestor(hwnd, 2) == hwnd;
            bool unowned = Native.GetWindow(hwnd, 4) == IntPtr.Zero;
            Native.Rect rect;
            bool rectRead = Native.GetWindowRect(hwnd, out rect);
            var item = new WindowEvent
            {
                Utc = DateTimeOffset.UtcNow, NativeEventTimeMs = eventTime,
                Event = eventId == 0x8002 ? "SHOW" : eventId == 0x8003 ? "HIDE" : "DESTROY",
                Pid = identity.Pid, ProcessStartUtc = identity.StartUtc, Executable = identity.Executable,
                Hwnd = hwnd.ToInt64(), IsRootWindow = root, IsUnowned = unowned,
                Visible = Native.IsWindowVisible(hwnd), RectRead = rectRead,
                Left = rect.Left, Top = rect.Top, Right = rect.Right, Bottom = rect.Bottom,
                Dpi = Native.GetDpiForWindow(hwnd)
            };
            CapturePresentation(item, hwnd);
            lock (gate) events.Add(item);
            // Capture the visible inventory immediately as well as on the sampling cadence.
            if (eventId == 0x8002) SampleWindows();
        }

        private void SampleWindows()
        {
            var found = new List<WindowSample>();
            Native.EnumWindows((hwnd, parameter) =>
            {
                if (!Native.IsWindowVisible(hwnd) || Native.GetWindow(hwnd, 4) != IntPtr.Zero) return true;
                uint pid;
                Native.GetWindowThreadProcessId(hwnd, out pid);
                ProcessIdentity identity = Resolve(pid);
                if (identity == null) return true;
                Native.Rect rect;
                bool rectRead = Native.GetWindowRect(hwnd, out rect);
                var sample = new WindowSample
                {
                    Pid = identity.Pid, ProcessStartUtc = identity.StartUtc, Executable = identity.Executable,
                    Hwnd = hwnd.ToInt64(), RectRead = rectRead, Left = rect.Left, Top = rect.Top,
                    Right = rect.Right, Bottom = rect.Bottom, Dpi = Native.GetDpiForWindow(hwnd)
                };
                CapturePresentation(sample, hwnd);
                found.Add(sample);
                return true;
            }, IntPtr.Zero);
            lock (gate)
            {
                sampleCount++;
                maximumWindows = Math.Max(maximumWindows, found.Count);
                lastWindows = found.ToArray();
            }
        }

        private static WindowBounds Bounds(Native.Rect rect)
        {
            return new WindowBounds { Left = rect.Left, Top = rect.Top, Right = rect.Right, Bottom = rect.Bottom };
        }

        private void CapturePresentation(WindowSample sample, IntPtr hwnd)
        {
            sample.IsZoomed = Native.IsZoomed(hwnd);
            IntPtr monitor = Native.MonitorFromWindow(hwnd, 2);
            sample.MonitorHandle = monitor.ToInt64();
            sample.IsTargetMonitor = monitor == targetMonitor && targetMonitor != IntPtr.Zero;
            var info = new Native.MonitorInfo { Size = Marshal.SizeOf(typeof(Native.MonitorInfo)) };
            sample.MonitorInfoRead = Native.GetMonitorInfo(monitor, ref info);
            sample.MonitorBounds = Bounds(info.Monitor);
            sample.WorkArea = Bounds(info.Work);
            Native.Rect frame;
            sample.ExtendedFrameRead = Native.DwmGetWindowAttribute(hwnd, 9, out frame, Marshal.SizeOf(typeof(Native.Rect))) == 0;
            sample.ExtendedFrameBounds = Bounds(frame);
            sample.NativeRectCoversWorkArea = sample.RectRead && sample.MonitorInfoRead
                && sample.Left <= info.Work.Left && sample.Top <= info.Work.Top
                && sample.Right >= info.Work.Right && sample.Bottom >= info.Work.Bottom;
            sample.ExtendedFrameMatchesWorkArea = sample.ExtendedFrameRead && sample.MonitorInfoRead
                && Math.Abs((long)frame.Left - info.Work.Left) <= 1 && Math.Abs((long)frame.Top - info.Work.Top) <= 1
                && Math.Abs((long)frame.Right - info.Work.Right) <= 1 && Math.Abs((long)frame.Bottom - info.Work.Bottom) <= 1;
            var placement = new Native.WindowPlacement { Length = Marshal.SizeOf(typeof(Native.WindowPlacement)) };
            sample.WindowPlacementRead = Native.GetWindowPlacement(hwnd, ref placement);
            sample.WindowPlacementShowCommand = placement.ShowCommand;
            // Retain raw WINDOWPLACEMENT coordinates; do not mislabel them screen coordinates.
            sample.NormalPlacementWorkspaceRaw = Bounds(placement.NormalPosition);
        }

        public void Dispose()
        {
            stop = true;
            if (!thread.Join(TimeSpan.FromSeconds(5))) throw new TimeoutException("Native observer did not stop.");
            ready.Dispose();
        }
    }

    public sealed class ProcessIdentity
    {
        public int Pid { get; set; }
        public string Executable { get; set; }
        public DateTime StartUtc { get; set; }
    }
    public class WindowSample
    {
        public int Pid { get; set; }
        public DateTime ProcessStartUtc { get; set; }
        public string Executable { get; set; }
        public long Hwnd { get; set; }
        public bool RectRead { get; set; }
        public int Left { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
        public uint Dpi { get; set; }
        public bool IsZoomed { get; set; }
        public long MonitorHandle { get; set; }
        public bool IsTargetMonitor { get; set; }
        public bool MonitorInfoRead { get; set; }
        public WindowBounds MonitorBounds { get; set; }
        public WindowBounds WorkArea { get; set; }
        public bool ExtendedFrameRead { get; set; }
        public WindowBounds ExtendedFrameBounds { get; set; }
        public bool NativeRectCoversWorkArea { get; set; }
        public bool ExtendedFrameMatchesWorkArea { get; set; }
        public bool WindowPlacementRead { get; set; }
        public uint WindowPlacementShowCommand { get; set; }
        public WindowBounds NormalPlacementWorkspaceRaw { get; set; }
    }
    public sealed class WindowBounds
    {
        public int Left { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
    }
    public sealed class WindowEvent : WindowSample
    {
        public DateTimeOffset Utc { get; set; }
        public uint NativeEventTimeMs { get; set; }
        public string Event { get; set; }
        public bool IsRootWindow { get; set; }
        public bool IsUnowned { get; set; }
        public bool Visible { get; set; }
    }
    public sealed class ObserverSnapshot
    {
        public DateTimeOffset StartedUtc { get; set; }
        public DateTimeOffset ObservedUtc { get; set; }
        public int ObserverPid { get; set; }
        public string[] ExactExecutablePaths { get; set; }
        public bool HookInstalled { get; set; }
        public bool PerMonitorV2ThreadContext { get; set; }
        public int TargetAnchorX { get; set; }
        public int TargetAnchorY { get; set; }
        public long TargetMonitorHandle { get; set; }
        public bool TargetMonitorRead { get; set; }
        public WindowBounds TargetMonitorBounds { get; set; }
        public WindowBounds TargetWorkArea { get; set; }
        public int SamplingIntervalMs { get; set; }
        public int SampleCount { get; set; }
        public int MaximumVisiblePrimaryWindows { get; set; }
        public WindowSample[] CurrentVisiblePrimaryWindows { get; set; }
        public ProcessIdentity[] ProcessIdentities { get; set; }
        public WindowEvent[] WindowEvents { get; set; }
        public int IdentityResolutionFailures { get; set; }
        public string Scope { get; set; }
    }
    internal static class Native
    {
        internal delegate void WinEventDelegate(IntPtr hook, uint eventId, IntPtr hwnd, int objectId, int childId, uint thread, uint time);
        internal delegate bool EnumWindowDelegate(IntPtr hwnd, IntPtr parameter);
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] internal struct MonitorInfo { public int Size; public Rect Monitor; public Rect Work; public uint Flags; }
        [StructLayout(LayoutKind.Sequential)] internal struct WindowPlacement { public int Length; public uint Flags; public uint ShowCommand; public Point MinimumPosition; public Point MaximumPosition; public Rect NormalPosition; }
        [StructLayout(LayoutKind.Sequential)] internal struct Message { public IntPtr Hwnd; public uint Id; public UIntPtr WParam; public IntPtr LParam; public uint Time; public Point Point; public uint Private; }
        [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetWinEventHook(uint minimum, uint maximum, IntPtr module, WinEventDelegate callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] internal static extern bool PeekMessage(out Message message, IntPtr hwnd, uint minimum, uint maximum, uint remove);
        [DllImport("user32.dll")] internal static extern bool TranslateMessage(ref Message message);
        [DllImport("user32.dll")] internal static extern IntPtr DispatchMessage(ref Message message);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] internal static extern bool GetWindowPlacement(IntPtr hwnd, ref WindowPlacement placement);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr hwnd, uint attribute, out Rect value, int bytes);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWindowDelegate callback, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    }
}
