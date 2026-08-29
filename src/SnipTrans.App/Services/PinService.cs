using ShareX.Tools;
using ShareX.Tools.Integration;
using System.Windows;

namespace SnipTrans.Services;

public sealed class PinService
{
    private readonly PinToScreenOptions _options = new()
    {
        TopMost = true,
        InitialOpacity = 100,
        InitialScale = 100,
        Border = true,
        Shadow = true
    };

    public void Pin(byte[] imageData)
    {
        ToolsIntegration.PinToScreen(imageData, _options, CopyToClipboard);
    }

    public void CloseAll() => ToolsIntegration.CloseAllPinnedImages();

    private static void CopyToClipboard(byte[] imageData)
    {
        Application.Current.Dispatcher.Invoke(() => Clipboard.SetImage(ImageService.ToBitmapImage(imageData)));
    }
}
