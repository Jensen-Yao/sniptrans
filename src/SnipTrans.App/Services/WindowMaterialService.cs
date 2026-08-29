using System.Runtime.InteropServices;

namespace SnipTrans.Services;

public static class WindowMaterialService
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaSystemBackdropType = 38;

    public static void Apply(IntPtr windowHandle, bool dark)
    {
        if (windowHandle == IntPtr.Zero || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        var darkValue = dark ? 1 : 0;
        var roundedCorners = 2;
        var mica = 2;
        DwmSetWindowAttribute(windowHandle, DwmwaUseImmersiveDarkMode, ref darkValue, sizeof(int));
        DwmSetWindowAttribute(windowHandle, DwmwaWindowCornerPreference, ref roundedCorners, sizeof(int));
        DwmSetWindowAttribute(windowHandle, DwmwaSystemBackdropType, ref mica, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int attributeValue,
        int attributeSize);
}
