using SnipTrans.Models;
using SnipTrans.Services;

namespace SnipTrans.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void SaveAndLoad_ProtectsApiSecretsWithDpapi()
    {
        var path = Path.Combine(Path.GetTempPath(), $"sniptrans-settings-{Guid.NewGuid():N}.json");
        try
        {
            var service = new SettingsService(path);
            var settings = new AppSettings
            {
                TranslationProvider = TranslationProviderKind.Baidu,
                BaiduAppId = "test-app-id",
                BaiduAppKey = "baidu-secret-value",
                OpenAiApiKey = "openai-secret-value",
                DeepLApiKey = "deepl-secret-value",
                CaptureHotkey = "Ctrl+Alt+A",
                TranslateHotkey = "F8",
                PinClipboardHotkey = string.Empty
            };

            service.Save(settings);

            var json = File.ReadAllText(path);
            Assert.DoesNotContain("baidu-secret-value", json);
            Assert.DoesNotContain("openai-secret-value", json);
            Assert.DoesNotContain("deepl-secret-value", json);

            var loaded = service.Load();
            Assert.Equal(settings.BaiduAppId, loaded.BaiduAppId);
            Assert.Equal(settings.BaiduAppKey, loaded.BaiduAppKey);
            Assert.Equal(settings.OpenAiApiKey, loaded.OpenAiApiKey);
            Assert.Equal(settings.DeepLApiKey, loaded.DeepLApiKey);
            Assert.Equal(settings.CaptureHotkey, loaded.CaptureHotkey);
            Assert.Equal(settings.TranslateHotkey, loaded.TranslateHotkey);
            Assert.Equal(settings.PinClipboardHotkey, loaded.PinClipboardHotkey);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Factory_CreatesBaiduProvider()
    {
        var settings = new AppSettings { TranslationProvider = TranslationProviderKind.Baidu };

        var provider = new TranslationServiceFactory(settings).Create();

        Assert.IsType<BaiduTranslationService>(provider);
    }
}
