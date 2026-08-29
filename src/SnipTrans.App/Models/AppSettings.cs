namespace SnipTrans.Models;

using System.Text.Json.Serialization;

public enum TranslationProviderKind
{
    Microsoft,
    Google,
    Baidu,
    OpenAiCompatible,
    DeepL
}

public sealed class AppSettings
{
    public const string DefaultCaptureHotkey = "Ctrl+Shift+1";
    public const string DefaultTranslateHotkey = "Ctrl+Shift+2";
    public const string DefaultPinClipboardHotkey = "Ctrl+Shift+3";

    public TranslationProviderKind TranslationProvider { get; set; } = TranslationProviderKind.Microsoft;
    public string SourceLanguage { get; set; } = "auto";
    public string TargetLanguage { get; set; } = "zh-CN";
    public string OcrLanguageTag { get; set; } = "en-US";
    public string OpenAiBaseUrl { get; set; } = "http://localhost:11434/v1";
    public string OpenAiModel { get; set; } = "qwen3:8b";
    [JsonIgnore]
    public string OpenAiApiKey { get; set; } = string.Empty;
    [JsonIgnore]
    public string DeepLApiKey { get; set; } = string.Empty;
    public string BaiduAppId { get; set; } = string.Empty;
    [JsonIgnore]
    public string BaiduAppKey { get; set; } = string.Empty;
    public string OpenAiApiKeyProtected { get; set; } = string.Empty;
    public string DeepLApiKeyProtected { get; set; } = string.Empty;
    public string BaiduAppKeyProtected { get; set; } = string.Empty;
    public bool DarkTheme { get; set; }
    public bool StartInTray { get; set; } = true;
    public bool CopyTranslationAfterCapture { get; set; }
    public bool PinTranslatedImageAfterCapture { get; set; }
    public bool IncludeCursor { get; set; }
    public string CaptureHotkey { get; set; } = DefaultCaptureHotkey;
    public string TranslateHotkey { get; set; } = DefaultTranslateHotkey;
    public string PinClipboardHotkey { get; set; } = DefaultPinClipboardHotkey;
    public int HistoryLimit { get; set; } = 100;
}
