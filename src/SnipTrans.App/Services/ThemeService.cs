using System.Windows;
using System.Windows.Media;

namespace SnipTrans.Services;

public static class ThemeService
{
    public static void Apply(bool dark)
    {
        Set("AppBackgroundBrush", dark ? "#1C1C1E" : "#F5F5F7");
        Set("PanelBrush", dark ? "#2C2C2E" : "#FFFFFF");
        Set("SurfaceBrush", dark ? "#3A3A3C" : "#F0F0F2");
        Set("SurfaceHoverBrush", dark ? "#48484A" : "#E7E7EA");
        Set("BorderBrush", dark ? "#4A4A4E" : "#D9D9DE");
        Set("TextPrimaryBrush", dark ? "#F5F5F7" : "#1D1D1F");
        Set("TextSecondaryBrush", dark ? "#A1A1A6" : "#6E6E73");
        Set("AccentBrush", dark ? "#0A84FF" : "#007AFF");
        Set("AccentTextBrush", "#FFFFFF");
        Set("WarmBrush", dark ? "#FF453A" : "#FF3B30");
        Set("SuccessBrush", dark ? "#30D158" : "#34C759");
    }

    private static void Set(string key, string color)
    {
        Application.Current.Resources[key] = new SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
    }
}
