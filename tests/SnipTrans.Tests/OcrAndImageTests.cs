using SnipTrans.Models;
using SnipTrans.Services;
using System.Drawing;
using System.Drawing.Imaging;

namespace SnipTrans.Tests;

public sealed class OcrAndImageTests
{
    [Fact]
    public async Task WindowsOcr_RecognizesGeneratedEnglishText()
    {
        var image = CreateTextImage("HELLO SNIPTRANS 2026");
        var service = new OcrService();

        var result = await service.RecognizeAsync(image, "en-US");

        Assert.Contains("HELLO", result.Text, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(result.Lines);
    }

    [Fact]
    public void RenderTranslatedImage_PreservesDimensionsAndProducesPng()
    {
        var image = CreateTextImage("Hello");
        var lines = new[] { new OcrTextLine("Hello", new Windows.Foundation.Rect(30, 35, 280, 70)) };

        var rendered = ImageService.RenderTranslatedImage(image, lines, ["你好"]);

        Assert.True(rendered.Length > 100);
        using var stream = new MemoryStream(rendered);
        using var bitmap = new Bitmap(stream);
        Assert.Equal(720, bitmap.Width);
        Assert.Equal(160, bitmap.Height);
    }

    private static byte[] CreateTextImage(string text)
    {
        using var bitmap = new Bitmap(720, 160, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        using var font = new Font("Arial", 44, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.Black);
        graphics.DrawString(text, font, brush, new PointF(24, 42));
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
