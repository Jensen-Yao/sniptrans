using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Media.Imaging;
using SnipTrans.Models;

namespace SnipTrans.Services;

public static class ImageService
{
    public static BitmapImage ToBitmapImage(byte[] data)
    {
        using var stream = new MemoryStream(data);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static byte[] RenderTranslatedImage(
        byte[] source,
        IReadOnlyList<OcrTextLine> lines,
        IReadOnlyList<string> translations)
    {
        using var input = new MemoryStream(source);
        using var bitmap = new Bitmap(input);
        using var canvas = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(canvas))
        {
            graphics.DrawImageUnscaled(bitmap, 0, 0);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            for (var index = 0; index < Math.Min(lines.Count, translations.Count); index++)
            {
                var text = translations[index].Trim();
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                var bounds = lines[index].Bounds;
                var rect = RectangleF.FromLTRB(
                    Math.Max(0, (float)bounds.X - 3),
                    Math.Max(0, (float)bounds.Y - 2),
                    Math.Min(canvas.Width, (float)(bounds.X + bounds.Width) + 3),
                    Math.Min(canvas.Height, (float)(bounds.Y + bounds.Height) + 2));

                if (rect.Width < 4 || rect.Height < 4)
                {
                    continue;
                }

                var background = SampleBackground(bitmap, rect);
                var foreground = background.GetBrightness() > 0.52f ? Color.FromArgb(245, 20, 28, 34) : Color.White;
                using var backgroundBrush = new SolidBrush(Color.FromArgb(238, background));
                using var foregroundBrush = new SolidBrush(foreground);
                using var outlinePen = new Pen(Color.FromArgb(145, 52, 209, 191), Math.Max(1f, rect.Height / 36f));

                graphics.FillRectangle(backgroundBrush, rect);
                graphics.DrawRectangle(outlinePen, rect.X, rect.Y, rect.Width, rect.Height);

                var fontSize = Math.Clamp(rect.Height * 0.58f, 8f, 34f);
                using var font = new Font("Microsoft YaHei UI", fontSize, FontStyle.Regular, GraphicsUnit.Pixel);
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.LineLimit
                };
                graphics.DrawString(text, font, foregroundBrush, rect, format);
            }
        }

        using var output = new MemoryStream();
        canvas.Save(output, ImageFormat.Png);
        return output.ToArray();
    }

    private static Color SampleBackground(Bitmap bitmap, RectangleF rect)
    {
        var points = new[]
        {
            new Point((int)rect.Left, (int)rect.Top),
            new Point((int)Math.Max(rect.Left, rect.Right - 1), (int)rect.Top),
            new Point((int)rect.Left, (int)Math.Max(rect.Top, rect.Bottom - 1)),
            new Point((int)Math.Max(rect.Left, rect.Right - 1), (int)Math.Max(rect.Top, rect.Bottom - 1))
        };

        var colors = points.Select(point => bitmap.GetPixel(
            Math.Clamp(point.X, 0, bitmap.Width - 1),
            Math.Clamp(point.Y, 0, bitmap.Height - 1))).ToArray();

        return Color.FromArgb(
            colors.Sum(color => color.R) / colors.Length,
            colors.Sum(color => color.G) / colors.Length,
            colors.Sum(color => color.B) / colors.Length);
    }
}
