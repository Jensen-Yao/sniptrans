using System.Diagnostics;

namespace SnipTrans.Services;

public static class DocumentationService
{
    private const string OnlineGuide = "https://github.com/Jensen-Yao/sniptrans/blob/main/USAGE.md";

    public static void OpenUsageGuide()
    {
        var localGuide = Path.Combine(AppContext.BaseDirectory, "USAGE.md");
        Process.Start(new ProcessStartInfo
        {
            FileName = File.Exists(localGuide) ? localGuide : OnlineGuide,
            UseShellExecute = true
        });
    }
}
