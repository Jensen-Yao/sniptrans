using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace SnipTrans.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    public const int CaptureHotkeyId = 0x5301;
    public const int TranslateHotkeyId = 0x5302;
    public const int PinClipboardHotkeyId = 0x5303;

    private const int WmHotkey = 0x0312;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private readonly IntPtr _windowHandle;
    private readonly HwndSource _source;

    public event EventHandler<int>? HotkeyPressed;

    public GlobalHotkeyService(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle)
                  ?? throw new InvalidOperationException("无法初始化全局快捷键窗口句柄。");
        _source.AddHook(WndProc);

        Register(CaptureHotkeyId, 0x31); // Ctrl+Shift+1
        Register(TranslateHotkeyId, 0x32); // Ctrl+Shift+2
        Register(PinClipboardHotkeyId, 0x33); // Ctrl+Shift+3
    }

    private void Register(int id, uint virtualKey)
    {
        if (!RegisterHotKey(_windowHandle, id, ModControl | ModShift, virtualKey))
        {
            throw new InvalidOperationException($"快捷键 Ctrl+Shift+{virtualKey - 0x30} 已被其他应用占用。");
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey)
        {
            HotkeyPressed?.Invoke(this, wParam.ToInt32());
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterHotKey(_windowHandle, CaptureHotkeyId);
        UnregisterHotKey(_windowHandle, TranslateHotkeyId);
        UnregisterHotKey(_windowHandle, PinClipboardHotkeyId);
        _source.RemoveHook(WndProc);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
