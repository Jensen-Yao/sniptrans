using System.Net.Http.Headers;
using System.Net.Http;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SnipTrans.Models;

namespace SnipTrans.Services;

public interface ITranslationService
{
    Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default);
}

public sealed class TranslationServiceFactory(AppSettings settings)
{
    public ITranslationService Create() => settings.TranslationProvider switch
    {
        TranslationProviderKind.Microsoft => new MicrosoftTranslationService(),
        TranslationProviderKind.Google => new GoogleTranslationService(),
        TranslationProviderKind.Baidu => new BaiduTranslationService(
            settings.BaiduAppId,
            settings.BaiduAppKey),
        TranslationProviderKind.OpenAiCompatible => new OpenAiCompatibleTranslationService(
            settings.OpenAiBaseUrl,
            settings.OpenAiModel,
            settings.OpenAiApiKey),
        TranslationProviderKind.DeepL => new DeepLTranslationService(settings.DeepLApiKey),
        _ => new GoogleTranslationService()
    };
}

// Adapted from STranslate's MIT-licensed MicrosoftBuiltIn translation plugin.
public sealed class MicrosoftTranslationService : ITranslationService
{
    private const string EdgeAuthUrl = "https://edge.microsoft.com/translate/auth";
    private const string EdgeApiEndpoint = "api-edge.cognitive.microsofttranslator.com";
    private const string LegacyApiEndpoint = "api.cognitive.microsofttranslator.com";
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(35) };
    private static readonly SemaphoreSlim TokenLock = new(1, 1);
    private static string? _edgeToken;
    private static DateTimeOffset _tokenExpiresAt;

    public async Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var chunks = SplitText(text, 950);
        var translated = new List<string>(chunks.Count);
        foreach (var chunk in chunks)
        {
            translated.Add(await TranslateChunkAsync(chunk, sourceLanguage, targetLanguage, cancellationToken));
        }

        return string.Join(Environment.NewLine, translated);
    }

    private static async Task<string> TranslateChunkAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken)
    {
        var source = NormalizeMicrosoftLanguage(sourceLanguage);
        var target = NormalizeMicrosoftLanguage(targetLanguage);
        var requestPath = BuildPath(EdgeApiEndpoint, source, target);

        try
        {
            var token = await GetEdgeTokenAsync(cancellationToken);
            using var request = CreateRequest($"https://{requestPath}", text);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await SendAndParseAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            var legacyPath = BuildPath(LegacyApiEndpoint, source, target);
            using var request = CreateRequest($"https://{legacyPath}", text);
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/127 Safari/537.36");
            request.Headers.TryAddWithoutValidation("X-MT-Signature", GetSignature(legacyPath));
            return await SendAndParseAsync(request, cancellationToken);
        }
    }

    private static HttpRequestMessage CreateRequest(string url, string text) => new(HttpMethod.Post, url)
    {
        Content = new StringContent(
            JsonSerializer.Serialize(new[] { new { Text = text } }),
            Encoding.UTF8,
            "application/json")
    };

    private static async Task<string> SendAndParseAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(responseText);
        return document.RootElement[0]
                   .GetProperty("translations")[0]
                   .GetProperty("text")
                   .GetString()?.Trim()
               ?? throw new InvalidOperationException("Microsoft 翻译没有返回有效结果。");
    }

    private static async Task<string> GetEdgeTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_edgeToken) && DateTimeOffset.UtcNow < _tokenExpiresAt - TimeSpan.FromMinutes(1))
        {
            return _edgeToken;
        }

        await TokenLock.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_edgeToken) && DateTimeOffset.UtcNow < _tokenExpiresAt - TimeSpan.FromMinutes(1))
            {
                return _edgeToken;
            }

            var token = (await HttpClient.GetStringAsync(EdgeAuthUrl, cancellationToken)).Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException("无法获取 Microsoft 翻译令牌。");
            }

            _edgeToken = token;
            _tokenExpiresAt = ParseJwtExpiration(token) ?? DateTimeOffset.UtcNow.AddMinutes(5);
            return token;
        }
        finally
        {
            TokenLock.Release();
        }
    }

    private static string BuildPath(string endpoint, string source, string target)
    {
        var path = $"{endpoint}/translate?api-version=3.0&to={Uri.EscapeDataString(target)}";
        if (!string.Equals(source, "auto", StringComparison.OrdinalIgnoreCase))
        {
            path += $"&from={Uri.EscapeDataString(source)}";
        }
        return path;
    }

    private static string NormalizeMicrosoftLanguage(string value) => value switch
    {
        "zh-CN" => "zh-Hans",
        "zh-TW" => "zh-Hant",
        _ => value
    };

    private static List<string> SplitText(string text, int limit)
    {
        var chunks = new List<string>();
        var remaining = text.Trim();
        while (remaining.Length > limit)
        {
            var split = remaining.LastIndexOfAny(['\n', '。', '.', '！', '？'], limit - 1);
            if (split < limit / 2)
            {
                split = limit;
            }
            chunks.Add(remaining[..split].Trim());
            remaining = remaining[split..].TrimStart();
        }
        if (remaining.Length > 0)
        {
            chunks.Add(remaining);
        }
        return chunks;
    }

    private static DateTimeOffset? ParseJwtExpiration(string token)
    {
        try
        {
            var payload = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
            return document.RootElement.TryGetProperty("exp", out var expiry) && expiry.TryGetInt64(out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static string GetSignature(string url)
    {
        var guid = Guid.NewGuid().ToString("N");
        var escapedUrl = Uri.EscapeDataString(url);
        var dateTime = DateTimeOffset.UtcNow.ToString("ddd, dd MMM yyyy HH:mm:ssG\\MT", CultureInfo.InvariantCulture);
        var bytes = Encoding.UTF8.GetBytes($"MSTranslatorAndroidApp{escapedUrl}{dateTime}{guid}".ToLowerInvariant());
        using var hmac = new HMACSHA256(PrivateKey);
        return $"MSTranslatorAndroidApp::{Convert.ToBase64String(hmac.ComputeHash(bytes))}::{dateTime}::{guid}";
    }

    private static readonly byte[] PrivateKey =
    [
        0xa2, 0x29, 0x3a, 0x3d, 0xd0, 0xdd, 0x32, 0x73,
        0x97, 0x7a, 0x64, 0xdb, 0xc2, 0xf3, 0x27, 0xf5,
        0xd7, 0xbf, 0x87, 0xd9, 0x45, 0x9d, 0xf0, 0x5a,
        0x09, 0x66, 0xc6, 0x30, 0xc6, 0x6a, 0xaa, 0x84,
        0x9a, 0x41, 0xaa, 0x94, 0x3a, 0xa8, 0xd5, 0x1a,
        0x6e, 0x4d, 0xaa, 0xc9, 0xa3, 0x70, 0x12, 0x35,
        0xc7, 0xeb, 0x12, 0xf6, 0xe8, 0x23, 0x07, 0x9e,
        0x47, 0x10, 0x95, 0x91, 0x88, 0x55, 0xd8, 0x17
    ];
}

// Adapted from STranslate's MIT-licensed GoogleBuiltIn translation plugin.
public sealed class GoogleTranslationService : ITranslationService
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(25) };

    public async Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var parameters = new Dictionary<string, string>
        {
            ["client"] = "gtx",
            ["dt"] = "t",
            ["dj"] = "1",
            ["ie"] = "UTF-8",
            ["oe"] = "UTF-8",
            ["sl"] = NormalizeGoogleLanguage(sourceLanguage, true),
            ["tl"] = NormalizeGoogleLanguage(targetLanguage, false),
            ["q"] = text
        };

        var query = string.Join("&", parameters.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        using var response = await HttpClient.GetAsync(
            $"https://translate.google.com/translate_a/single?{query}",
            cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("sentences", out var sentences))
        {
            throw new InvalidOperationException("Google 翻译没有返回有效结果。");
        }

        var translated = string.Concat(sentences.EnumerateArray().Select(sentence =>
            sentence.TryGetProperty("trans", out var value) ? value.GetString() : string.Empty));
        return translated.Trim();
    }

    private static string NormalizeGoogleLanguage(string value, bool source)
    {
        if (source && string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
        {
            return "auto";
        }

        return value switch
        {
            "zh-Hans" => "zh-CN",
            "zh-Hant" => "zh-TW",
            _ => value
        };
    }
}

// Adapted from STranslate's MIT-licensed Baidu translation plugin.
public sealed class BaiduTranslationService(string appId, string appKey) : ITranslationService
{
    private const string Endpoint = "https://fanyi-api.baidu.com/api/trans/vip/translate";
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(35) };

    public async Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(appKey))
        {
            throw new InvalidOperationException("请先在设置中填写百度翻译 APP ID 和密钥。");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var salt = Random.Shared.NextInt64(100000, 999999999).ToString();
        var signSource = appId + text + salt + appKey;
        var signBytes = System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(signSource));
        var sign = Convert.ToHexString(signBytes).ToLowerInvariant();

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["q"] = text,
            ["from"] = NormalizeBaiduLanguage(sourceLanguage, true),
            ["to"] = NormalizeBaiduLanguage(targetLanguage, false),
            ["appid"] = appId,
            ["salt"] = salt,
            ["sign"] = sign
        });
        using var response = await HttpClient.PostAsync(Endpoint, content, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(responseText);
        if (document.RootElement.TryGetProperty("error_code", out var errorCode))
        {
            var code = errorCode.GetString() ?? errorCode.ToString();
            var message = document.RootElement.TryGetProperty("error_msg", out var errorMessage)
                ? errorMessage.GetString()
                : null;
            throw new InvalidOperationException($"百度翻译错误 {code}：{GetBaiduErrorMessage(code, message)}");
        }

        if (!document.RootElement.TryGetProperty("trans_result", out var results))
        {
            throw new InvalidOperationException("百度翻译没有返回有效结果。");
        }

        return string.Join(Environment.NewLine, results.EnumerateArray().Select(item =>
            item.TryGetProperty("dst", out var value) ? value.GetString() : string.Empty)
            .Where(value => !string.IsNullOrWhiteSpace(value))!).Trim();
    }

    private static string NormalizeBaiduLanguage(string value, bool source) => value switch
    {
        "auto" when source => "auto",
        "zh-CN" or "zh-Hans" => "zh",
        "zh-TW" or "zh-Hant" => "cht",
        "ja" or "ja-JP" => "jp",
        "ko" or "ko-KR" => "kor",
        "fr" or "fr-FR" => "fra",
        "es" or "es-ES" => "spa",
        _ => value.Split('-')[0].ToLowerInvariant()
    };

    private static string GetBaiduErrorMessage(string code, string? fallback) => code switch
    {
        "52001" => "请求超时，请重试。",
        "52002" => "系统错误，请稍后重试。",
        "52003" => "未授权用户，请检查 APP ID。",
        "54000" => "请求参数错误。",
        "54001" => "签名错误，请检查密钥。",
        "54003" => "访问频率受限，请稍后重试。",
        "54004" => "账户余额不足。",
        "54005" => "长文本请求过于频繁。",
        "58000" => "客户端 IP 不在允许范围内。",
        "58001" => "当前语言方向不支持。",
        "58002" => "服务已关闭。",
        "90107" => "认证未通过或权限不足。",
        _ => fallback ?? "未知错误。"
    };
}

public sealed class OpenAiCompatibleTranslationService(
    string baseUrl,
    string model,
    string apiKey) : ITranslationService
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromMinutes(2) };

    public async Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var url = baseUrl.TrimEnd('/');
        if (!url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            url += "/chat/completions";
        }

        var source = sourceLanguage == "auto" ? "automatically detected language" : sourceLanguage;
        var payload = new
        {
            model,
            temperature = 0.1,
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = $"Translate from {source} to {targetLanguage}. Return only the translation. Preserve line breaks and technical terms."
                },
                new { role = "user", content = text }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(responseText);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        return content?.Trim() ?? string.Empty;
    }
}

public sealed class DeepLTranslationService(string apiKey) : ITranslationService
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(40) };

    public async Task<string> TranslateAsync(
        string text,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("请先在设置中填写 DeepL API Key。");
        }

        var fields = new List<KeyValuePair<string, string>>
        {
            new("text", text),
            new("target_lang", NormalizeDeepLLanguage(targetLanguage))
        };
        if (!string.Equals(sourceLanguage, "auto", StringComparison.OrdinalIgnoreCase))
        {
            fields.Add(new("source_lang", NormalizeDeepLLanguage(sourceLanguage)));
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api-free.deepl.com/v2/translate")
        {
            Content = new FormUrlEncodedContent(fields)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("DeepL-Auth-Key", apiKey);

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(responseText);
        return document.RootElement.GetProperty("translations")[0].GetProperty("text").GetString()?.Trim()
               ?? string.Empty;
    }

    private static string NormalizeDeepLLanguage(string value) => value switch
    {
        "zh-CN" or "zh-Hans" => "ZH-HANS",
        "zh-TW" or "zh-Hant" => "ZH-HANT",
        _ => value.Split('-')[0].ToUpperInvariant()
    };
}
