using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DungeonMarketplace.Desktop;

public partial class MainWindow : Window
{
    private readonly List<object> _nativeEvents = [];
    public IReadOnlyList<object> NativeEvents => _nativeEvents;
    public nint NativeHandle { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        ContentRendered += (_, _) => Capture("ContentRendered");
        Closing += OnClosing;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        NativeHandle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(NativeHandle).AddHook(WindowHook);
        NativeMethods.SetWindowPos(NativeHandle, 0, 2700, -200, 0, 0, 0x0015);
        Capture("SourceInitializedBeforeShow");
    }

    private nint WindowHook(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x0046 && lParam != 0) // WM_WINDOWPOSCHANGING, before native visibility.
        {
            var position = Marshal.PtrToStructure<NativeMethods.WindowPosition>(lParam);
            position.X = 2700;
            position.Y = -200;
            position.Flags &= ~0x0002u; // Enforce the physical origin even on WPF's show pass.
            Marshal.StructureToPtr(position, lParam, false);
        }
        if (message == 0x0018 && wParam != 0) Capture("WM_SHOWWINDOW");
        return 0;
    }

    public object Capture(string stage)
    {
        NativeMethods.GetWindowRect(NativeHandle, out var rect);
        var capture = new { Stage = stage, Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId,
            Hwnd = NativeHandle.ToInt64(), rect.Left, rect.Top, rect.Right, rect.Bottom,
            Dpi = NativeMethods.GetDpiForWindow(NativeHandle), Visible = NativeMethods.IsWindowVisible(NativeHandle) };
        _nativeEvents.Add(capture);
        return capture;
    }

    private async void Exit_Click(object sender, RoutedEventArgs e) => await ((App)Application.Current).StopAsync();
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        await ((App)Application.Current).StopAsync();
    }
}

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct WindowPosition { public nint Hwnd, InsertAfter; public int X, Y, Width, Height; public uint Flags; }
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
    [DllImport("kernel32.dll", SetLastError = true)] internal static extern bool IsWow64Process2(nint process, out ushort processMachine, out ushort nativeMachine);
}
