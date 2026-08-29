using Windows.Foundation;

namespace SnipTrans.Models;

public sealed record OcrTextLine(string Text, Rect Bounds);

public sealed record OcrDocument(string Text, IReadOnlyList<OcrTextLine> Lines)
{
    public static OcrDocument Empty { get; } = new(string.Empty, []);
}

public sealed record CaptureResult(
    byte[] ImageData,
    int Width,
    int Height,
    int ScreenX,
    int ScreenY);

public sealed record TranslationResult(
    string FullText,
    byte[]? TranslatedImageData,
    IReadOnlyList<string> TranslatedLines);
