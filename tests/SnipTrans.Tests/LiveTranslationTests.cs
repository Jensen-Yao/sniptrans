using SnipTrans.Services;
using SnipTrans.Models;
using System.Drawing;
using System.Drawing.Imaging;

namespace SnipTrans.Tests;

public sealed class LiveTranslationTests
{
    [Fact]
    public async Task MicrosoftProvider_TranslatesSimpleText_WhenLiveTestsAreEnabled()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("SNIPTRANS_LIVE_TESTS"),
                "1",
                StringComparison.Ordinal))
        {
            return;
        }

        var service = new MicrosoftTranslationService();

        var translated = await service.TranslateAsync("Hello world", "en", "zh-CN");

        Assert.False(string.IsNullOrWhiteSpace(translated));
        Assert.DoesNotContain("Hello world", translated, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ScreenshotWorkflow_OcrTranslatesAndRenders_WhenLiveTestsAreEnabled()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("SNIPTRANS_LIVE_TESTS"),
                "1",
                StringComparison.Ordinal))
        {
            return;
        }

        using var bitmap = new Bitmap(760, 180, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font("Arial", 48, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            graphics.Clear(Color.White);
            graphics.DrawString("HELLO WORLD", font, Brushes.Black, 28, 48);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        var workflow = new TranslationWorkflowService(new OcrService());
        var settings = new AppSettings
        {
            TranslationProvider = TranslationProviderKind.Microsoft,
            SourceLanguage = "en",
            TargetLanguage = "zh-CN",
            OcrLanguageTag = "en-US"
        };

        var (document, translation) = await workflow.TranslateImageAsync(stream.ToArray(), settings);

        Assert.Contains("HELLO", document.Text, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(translation.FullText));
        Assert.NotNull(translation.TranslatedImageData);
    }
}
