using ShareX.HelpersLib;
using ShareX.ImageEditor.Integration;
using ShareX.ScreenCaptureLib;
using ShareX.ScreenCaptureLib.Presentation.RegionCapture;
using SkiaSharp;
using SnipTrans.Models;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace SnipTrans.Services;

public sealed class CaptureService
{
    public async Task<CaptureResult?> CaptureRegionAsync(bool includeCursor, bool enableAnnotations)
    {
        var options = new RegionCaptureOptions
        {
            ActiveMonitorMode = false
        };

        var screenshot = new Screenshot { CaptureCursor = false };
        var screenBounds = CaptureHelpers.GetScreenBounds();

        SKBitmap frozenScreenshot;
        using (var canvas = screenshot.CaptureFullscreen())
        {
            frozenScreenshot = GdiSkiaBitmapConverter.ToSKBitmap(canvas);
        }

        SKBitmap? cursorBitmap = null;
        var cursorPosition = Point.Empty;
        if (includeCursor)
        {
            var cursorData = new CursorData();
            if (cursorData.IsVisible)
            {
                using var cursor = cursorData.ToBitmap();
                cursorBitmap = GdiSkiaBitmapConverter.ToSKBitmap(cursor);
                cursorPosition = new Point(
                    cursorData.DrawPosition.X - screenBounds.X,
                    cursorData.DrawPosition.Y - screenBounds.Y);
            }
        }

        var request = new AvaloniaRegionCaptureRequest
        {
            Screenshot = frozenScreenshot,
            ScreenBounds = screenBounds,
            CaptureOptions = options,
            EditorOptions = new ImageEditorOptions(),
            EnableAnnotations = enableAnnotations,
            CursorBitmap = cursorBitmap,
            CursorPosition = cursorPosition
        };

        var captureTask = RegionCaptureIntegration.CaptureAsync(request);
        await Task.Delay(120);
        BringCaptureWindowToFront();
        var result = await captureTask;
        if (result is null)
        {
            return null;
        }

        using (result.Image)
        using (var encoded = result.Image.Encode(SKEncodedImageFormat.Png, 100))
        {
            return new CaptureResult(
                encoded.ToArray(),
                result.Image.Width,
                result.Image.Height,
                result.ScreenRectangle.X,
                result.ScreenRectangle.Y);
        }
    }

    private static void BringCaptureWindowToFront()
    {
        var processId = (uint)Environment.ProcessId;
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var ownerProcessId);
            if (ownerProcessId != processId || !IsWindowVisible(window))
            {
                return true;
            }

            var title = new StringBuilder(128);
            GetWindowText(window, title, title.Capacity);
            if (!title.ToString().Contains("捕捉", StringComparison.OrdinalIgnoreCase) &&
                !title.ToString().Contains("capture", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            SetForegroundWindow(window);
            return false;
        }, IntPtr.Zero);
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);
}
