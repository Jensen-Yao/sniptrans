namespace SnipTrans.Models;

public sealed class CaptureHistoryItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public string SourceImagePath { get; set; } = string.Empty;
    public string? TranslatedImagePath { get; set; }
    public string SourceText { get; set; } = string.Empty;
    public string TranslatedText { get; set; } = string.Empty;
    public string SourceLanguage { get; set; } = "auto";
    public string TargetLanguage { get; set; } = "zh-CN";

    public string DisplayTime => CreatedAt.LocalDateTime.ToString("MM-dd HH:mm");
    public string PreviewText => string.IsNullOrWhiteSpace(TranslatedText)
        ? SourceText.ReplaceLineEndings(" ").Trim()
        : TranslatedText.ReplaceLineEndings(" ").Trim();
}
