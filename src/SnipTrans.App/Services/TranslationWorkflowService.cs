using SnipTrans.Models;

namespace SnipTrans.Services;

public sealed class TranslationWorkflowService(OcrService ocrService)
{
    public async Task<(OcrDocument Document, TranslationResult Translation)> TranslateImageAsync(
        byte[] imageData,
        AppSettings settings,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        progress?.Report("正在使用 Windows OCR 识别文字...");
        var document = await ocrService.RecognizeAsync(imageData, settings.OcrLanguageTag, cancellationToken);
        if (string.IsNullOrWhiteSpace(document.Text))
        {
            return (document, new TranslationResult(string.Empty, null, []));
        }

        progress?.Report($"正在通过 {GetProviderName(settings.TranslationProvider)} 翻译...");
        var service = new TranslationServiceFactory(settings).Create();
        var fullText = await service.TranslateAsync(
            document.Text,
            settings.SourceLanguage,
            settings.TargetLanguage,
            cancellationToken);

        string[] translatedLines = [];
        byte[]? translatedImage = null;
        if (document.Lines.Count is > 0 and <= 24)
        {
            translatedLines = new string[document.Lines.Count];
            using var gate = new SemaphoreSlim(3);
            var tasks = document.Lines.Select(async (line, index) =>
            {
                await gate.WaitAsync(cancellationToken);
                try
                {
                    translatedLines[index] = await service.TranslateAsync(
                        line.Text,
                        settings.SourceLanguage,
                        settings.TargetLanguage,
                        cancellationToken);
                }
                finally
                {
                    gate.Release();
                }
            });

            await Task.WhenAll(tasks);
            progress?.Report("正在生成译文覆盖图...");
            translatedImage = ImageService.RenderTranslatedImage(imageData, document.Lines, translatedLines);
        }

        return (document, new TranslationResult(fullText, translatedImage, translatedLines));
    }

    public static string GetProviderName(TranslationProviderKind provider) => provider switch
    {
        TranslationProviderKind.Microsoft => "Microsoft",
        TranslationProviderKind.Google => "Google",
        TranslationProviderKind.Baidu => "百度翻译",
        TranslationProviderKind.OpenAiCompatible => "OpenAI / Ollama",
        TranslationProviderKind.DeepL => "DeepL",
        _ => provider.ToString()
    };
}
