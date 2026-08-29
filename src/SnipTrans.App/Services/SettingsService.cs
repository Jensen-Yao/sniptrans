using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using SnipTrans.Models;

namespace SnipTrans.Services;

public sealed class SettingsService
{
    private readonly string _settingsFile;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public SettingsService(string? settingsFile = null)
    {
        _settingsFile = settingsFile ?? AppPaths.SettingsFile;
    }

    public AppSettings Load()
    {
        EnsureSettingsDirectory();

        if (!File.Exists(_settingsFile))
        {
            return new AppSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_settingsFile), JsonOptions)
                           ?? new AppSettings();
            settings.OpenAiApiKey = Unprotect(settings.OpenAiApiKeyProtected);
            settings.DeepLApiKey = Unprotect(settings.DeepLApiKeyProtected);
            settings.BaiduAppKey = Unprotect(settings.BaiduAppKeyProtected);
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        EnsureSettingsDirectory();
        settings.OpenAiApiKeyProtected = Protect(settings.OpenAiApiKey);
        settings.DeepLApiKeyProtected = Protect(settings.DeepLApiKey);
        settings.BaiduAppKeyProtected = Protect(settings.BaiduAppKey);
        File.WriteAllText(_settingsFile, JsonSerializer.Serialize(settings, JsonOptions));
    }

    private void EnsureSettingsDirectory()
    {
        var directory = Path.GetDirectoryName(_settingsFile);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static string Protect(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(value),
            Encoding.UTF8.GetBytes("SnipTrans/settings/v1"),
            DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(encrypted);
    }

    private static string Unprotect(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        try
        {
            var decrypted = ProtectedData.Unprotect(
                Convert.FromBase64String(value),
                Encoding.UTF8.GetBytes("SnipTrans/settings/v1"),
                DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decrypted);
        }
        catch
        {
            return string.Empty;
        }
    }
}
