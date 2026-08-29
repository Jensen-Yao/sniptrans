using SnipTrans.Models;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace SnipTrans.Services;

public sealed class OcrService
{
    public async Task<OcrDocument> RecognizeAsync(
        byte[] imageData,
        string languageTag,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream))
        {
            writer.WriteBytes(imageData);
            await writer.StoreAsync();
            await writer.FlushAsync();
            writer.DetachStream();
        }

        stream.Seek(0);
        var decoder = await BitmapDecoder.CreateAsync(stream);
        using var softwareBitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied);

        OcrEngine? engine = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(languageTag) && !languageTag.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                engine = OcrEngine.TryCreateFromLanguage(new Language(languageTag));
            }
        }
        catch
        {
            // Fall through to the user's installed OCR languages.
        }

        engine ??= OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine is null)
        {
            throw new InvalidOperationException("没有找到可用的 Windows OCR 语言包，请在系统设置中安装对应语言。");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await engine.RecognizeAsync(softwareBitmap);
        var lines = new List<OcrTextLine>();

        foreach (var line in result.Lines)
        {
            if (line.Words.Count == 0 || string.IsNullOrWhiteSpace(line.Text))
            {
                continue;
            }

            var left = line.Words.Min(word => word.BoundingRect.X);
            var top = line.Words.Min(word => word.BoundingRect.Y);
            var right = line.Words.Max(word => word.BoundingRect.X + word.BoundingRect.Width);
            var bottom = line.Words.Max(word => word.BoundingRect.Y + word.BoundingRect.Height);
            lines.Add(new OcrTextLine(line.Text, new Windows.Foundation.Rect(left, top, right - left, bottom - top)));
        }

        return new OcrDocument(result.Text?.Trim() ?? string.Empty, lines);
    }
}
