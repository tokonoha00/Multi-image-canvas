using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MultiImageCanvas;

internal sealed class MouseShortcutHook : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmMButtonDown = 0x0207;
    private const int WmMouseWheel = 0x020A;
    private const int WmXButtonDown = 0x020B;
    private const int WmMouseHWheel = 0x020E;

    private readonly HookProc _callback;
    private IntPtr _handle;
    private Func<Keys, bool>? _handler;

    public MouseShortcutHook() => _callback = HookCallback;

    internal bool IsRunning => _handle != IntPtr.Zero;
    internal int LastError { get; private set; }

    public void Start(Func<Keys, bool> handler)
    {
        _handler = handler;
        if (_handle != IntPtr.Zero) return;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        _handle = SetWindowsHookEx(WhMouseLl, _callback, GetModuleHandle(module?.ModuleName), 0);
        LastError = _handle == IntPtr.Zero ? Marshal.GetLastWin32Error() : 0;
    }

    public void Stop()
    {
        if (_handle == IntPtr.Zero) return;
        UnhookWindowsHookEx(_handle);
        _handle = IntPtr.Zero;
    }

    public void Dispose() => Stop();

    public static bool IsCurrentProcessForeground()
    {
        var foreground = GetForegroundWindow();
        if (foreground == IntPtr.Zero) return false;
        GetWindowThreadProcessId(foreground, out uint processId);
        return processId == Environment.ProcessId;
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0 && _handler != null)
        {
            var data = Marshal.PtrToStructure<MsllHookStruct>(lParam);
            int message = wParam.ToInt32();
            var gesture = message switch
            {
                WmMButtonDown => KeyMap.FromMouseButton(MouseButtons.Middle, Control.ModifierKeys),
                WmXButtonDown => KeyMap.FromMouseButton(
                    ((data.MouseData >> 16) & 0xffff) == 1 ? MouseButtons.XButton1 : MouseButtons.XButton2,
                    Control.ModifierKeys),
                WmMouseWheel => KeyMap.FromMouseWheel((short)(data.MouseData >> 16), false, Control.ModifierKeys),
                WmMouseHWheel => KeyMap.FromMouseWheel((short)(data.MouseData >> 16), true, Control.ModifierKeys),
                _ => Keys.None,
            };
            if (gesture != Keys.None && _handler(gesture)) return new IntPtr(1);
        }
        return CallNextHookEx(_handle, code, wParam, lParam);
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MsllHookStruct
    {
        public Point Point;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
}
