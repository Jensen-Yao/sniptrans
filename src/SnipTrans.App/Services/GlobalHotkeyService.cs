using System.Runtime.InteropServices;
using System.Windows.Interop;
using SnipTrans.Models;

namespace SnipTrans.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    public const int CaptureHotkeyId = 0x5301;
    public const int TranslateHotkeyId = 0x5302;
    public const int PinClipboardHotkeyId = 0x5303;

    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private readonly IntPtr _windowHandle;
    private readonly HwndSource _source;
    private readonly List<int> _registeredIds = [];
    private bool _disposed;

    public event EventHandler<int>? HotkeyPressed;

    public GlobalHotkeyService(IntPtr windowHandle, AppSettings settings)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle)
                  ?? throw new InvalidOperationException("无法初始化全局快捷键窗口句柄。");

        var registrations = GetRegistrations(settings);
        Validate(registrations);
        _source.AddHook(WndProc);

        try
        {
            foreach (var registration in registrations.Where(item => item.Gesture is not null))
            {
                Register(registration.Id, registration.Name, registration.Gesture!.Value);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static void Validate(AppSettings settings) => Validate(GetRegistrations(settings));

    private static void Validate(IReadOnlyList<HotkeyRegistration> registrations)
    {
        var duplicates = registrations
            .Where(item => item.Gesture is not null)
            .GroupBy(item => (item.Gesture!.Value.Modifiers, item.Gesture.Value.VirtualKey))
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicates is not null)
        {
            throw new InvalidOperationException($"快捷键 {duplicates.First().Gesture!.Value.DisplayText} 被重复使用。");
        }
    }

    private static IReadOnlyList<HotkeyRegistration> GetRegistrations(AppSettings settings) =>
    [
        CreateRegistration(CaptureHotkeyId, "截图菜单", settings.CaptureHotkey),
        CreateRegistration(TranslateHotkeyId, "截图翻译", settings.TranslateHotkey),
        CreateRegistration(PinClipboardHotkeyId, "剪贴板贴图", settings.PinClipboardHotkey)
    ];

    private static HotkeyRegistration CreateRegistration(int id, string name, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return new HotkeyRegistration(id, name, null);
        }

        try
        {
            return new HotkeyRegistration(id, name, GlobalHotkeyGesture.Parse(value));
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException($"{name}的快捷键无效：{ex.Message}", ex);
        }
    }

    private void Register(int id, string name, GlobalHotkeyGesture gesture)
    {
        if (!RegisterHotKey(_windowHandle, id, gesture.Modifiers | ModNoRepeat, gesture.VirtualKey))
        {
            throw new InvalidOperationException($"{name}快捷键 {gesture.DisplayText} 已被其他应用占用。");
        }

        _registeredIds.Add(id);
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
        if (_disposed)
        {
            return;
        }

        foreach (var id in _registeredIds)
        {
            UnregisterHotKey(_windowHandle, id);
        }
        _registeredIds.Clear();
        _source.RemoveHook(WndProc);
        _disposed = true;
    }

    private sealed record HotkeyRegistration(int Id, string Name, GlobalHotkeyGesture? Gesture);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
