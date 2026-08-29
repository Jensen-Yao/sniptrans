namespace SnipTrans.Services;

public static class AppPaths
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SnipTrans");

    public static string CaptureDirectory { get; } = Path.Combine(DataDirectory, "captures");
    public static string SettingsFile { get; } = Path.Combine(DataDirectory, "settings.json");
    public static string HistoryFile { get; } = Path.Combine(DataDirectory, "history.json");

    public static void EnsureCreated()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(CaptureDirectory);
    }
}
