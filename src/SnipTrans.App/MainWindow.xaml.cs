using Microsoft.Win32;
using ShareX.ImageEditor.Integration;
using SnipTrans.Models;
using SnipTrans.Services;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace SnipTrans.App;

public partial class MainWindow : Window
{
    public event EventHandler<TrayNotificationEventArgs>? TrayNotificationRequested;
    public event EventHandler? HotkeysChanged;
    public bool SuppressDialogs { get; set; }
    public string CaptureHotkeyDisplay => _settings.CaptureHotkey;
    public string TranslateHotkeyDisplay => _settings.TranslateHotkey;
    public string PinClipboardHotkeyDisplay => _settings.PinClipboardHotkey;
    private readonly CaptureService _captureService = new();
    private readonly OcrService _ocrService = new();
    private readonly PinService _pinService = new();
    private readonly SettingsService _settingsService = new();
    private readonly HistoryService _historyService = new();
    private readonly TranslationWorkflowService _workflowService;
    private readonly ObservableCollection<CaptureHistoryItem> _history;

    private AppSettings _settings;
    private GlobalHotkeyService? _hotkeys;
    private CancellationTokenSource? _operationCancellation;
    private CaptureHistoryItem? _currentHistory;
    private byte[]? _sourceImageData;
    private byte[]? _translatedImageData;
    private bool _isBusy;
    private bool _allowClose;

    private static readonly IReadOnlyList<LanguageOption> Languages =
    [
        new("自动检测", "auto"),
        new("简体中文", "zh-CN"),
        new("繁体中文", "zh-TW"),
        new("英语", "en"),
        new("日语", "ja"),
        new("韩语", "ko"),
        new("法语", "fr"),
        new("德语", "de"),
        new("西班牙语", "es"),
        new("俄语", "ru"),
        new("葡萄牙语", "pt"),
        new("意大利语", "it")
    ];

    private static readonly IReadOnlyList<LanguageOption> OcrLanguages =
    [
        new("跟随系统", "auto"),
        new("英语", "en-US"),
        new("简体中文", "zh-CN"),
        new("繁体中文", "zh-TW"),
        new("日语", "ja-JP"),
        new("韩语", "ko-KR"),
        new("法语", "fr-FR"),
        new("德语", "de-DE"),
        new("西班牙语", "es-ES")
    ];

    private static readonly IReadOnlyList<TranslationProviderOption> TranslationProviders =
    [
        new("Microsoft（免密钥）", TranslationProviderKind.Microsoft),
        new("百度翻译", TranslationProviderKind.Baidu),
        new("OpenAI / Ollama", TranslationProviderKind.OpenAiCompatible),
        new("DeepL", TranslationProviderKind.DeepL),
        new("Google", TranslationProviderKind.Google)
    ];

    public MainWindow()
    {
        InitializeComponent();
        _settings = _settingsService.Load();
        _history = _historyService.Load();
        _workflowService = new TranslationWorkflowService(_ocrService);

        SourceLanguageCombo.ItemsSource = Languages;
        TargetLanguageCombo.ItemsSource = Languages.Where(language => language.Code != "auto").ToList();
        OcrLanguageCombo.ItemsSource = OcrLanguages;
        ProviderCombo.ItemsSource = TranslationProviders;
        HistoryList.ItemsSource = _history;

        LoadSettingsIntoUi();
        ThemeService.Apply(_settings.DarkTheme);

        SourceInitialized += MainWindow_SourceInitialized;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;
        StateChanged += MainWindow_StateChanged;
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            RegisterHotkeys(_settings);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }

        WindowMaterialService.Apply(new WindowInteropHelper(this).Handle, _settings.DarkTheme);
    }

    private async void Hotkeys_HotkeyPressed(object? sender, int hotkeyId)
    {
        switch (hotkeyId)
        {
            case GlobalHotkeyService.CaptureHotkeyId:
                await CaptureAsync(translate: false);
                break;
            case GlobalHotkeyService.TranslateHotkeyId:
                await CaptureAsync(translate: true);
                break;
            case GlobalHotkeyService.PinClipboardHotkeyId:
                PinClipboardImage();
                break;
        }
    }

    private async void CaptureButton_Click(object sender, RoutedEventArgs e) => await CaptureAsync(translate: false);

    private async void CaptureTranslateButton_Click(object sender, RoutedEventArgs e) => await CaptureAsync(translate: true);

    public Task ExecuteCaptureAsync(bool translate) => CaptureAsync(translate);

    private async Task CaptureAsync(bool translate)
    {
        if (_isBusy)
        {
            return;
        }

        SyncSettingsFromUi();
        SetBusy(true, translate ? "准备截图翻译..." : "准备截图...");
        var showControlCenterAfterCapture = IsVisible;
        HideToTray();
        await Task.Delay(160);

        try
        {
            var capture = await _captureService.CaptureRegionAsync(_settings.IncludeCursor, enableAnnotations: true);
            if (capture is null)
            {
                SetStatus("已取消截图");
                return;
            }

            LoadSourceImage(capture.ImageData, capture.Width, capture.Height);
            OcrTextBox.Clear();
            TranslationTextBox.Clear();
            SetTranslatedImage(null);
            _currentHistory = AddHistoryEntry(capture.ImageData);

            var action = CaptureAction.Translate;
            ShareX.ImageEditor.Core.Annotations.EditorTool? selectedEditTool = null;
            if (!translate)
            {
                var actionWindow = new CaptureActionWindow(capture);
                actionWindow.ShowDialog();
                action = actionWindow.SelectedAction;
                selectedEditTool = actionWindow.SelectedEditTool;
            }

            switch (action)
            {
                case CaptureAction.Copy:
                    CopyImageToClipboard(capture.ImageData);
                    SetStatus("截图已复制到剪贴板");
                    break;
                case CaptureAction.Edit:
                    showControlCenterAfterCapture = true;
                    EditCapturedImage(capture.ImageData, selectedEditTool);
                    break;
                case CaptureAction.Translate:
                    showControlCenterAfterCapture = true;
                    ShowControlCenter();
                    await TranslateCurrentImageAsync();
                    break;
                case CaptureAction.Pin:
                    _pinService.Pin(capture.ImageData);
                    SetStatus("截图已贴到屏幕");
                    break;
                case CaptureAction.Save:
                    SaveImageData(capture.ImageData);
                    break;
                case CaptureAction.OpenWorkbench:
                    showControlCenterAfterCapture = true;
                    SetStatus("截图已在工作台中打开");
                    break;
                default:
                    SetStatus("截图已保存到历史");
                    break;
            }
        }
        catch (Exception ex)
        {
            ShowError("截图失败", ex);
        }
        finally
        {
            if (showControlCenterAfterCapture)
            {
                ShowControlCenter();
            }
            SetBusy(false);
        }
    }

    private async void TranslateCurrentButton_Click(object sender, RoutedEventArgs e)
    {
        await TranslateCurrentImageAsync();
    }

    private async Task TranslateCurrentImageAsync(bool persistHistory = true)
    {
        if (_sourceImageData is null)
        {
            SetStatus("请先截图或打开一张图片", true);
            return;
        }

        SyncSettingsFromUi();
        _operationCancellation?.Cancel();
        _operationCancellation?.Dispose();
        _operationCancellation = new CancellationTokenSource();
        var token = _operationCancellation.Token;
        SetBusy(true, "正在识别...");

        try
        {
            var progress = new Progress<string>(message => SetStatus(message));
            var (document, translation) = await _workflowService.TranslateImageAsync(
                _sourceImageData,
                _settings,
                progress,
                token);

            OcrTextBox.Text = document.Text;
            TranslationTextBox.Text = translation.FullText;
            SetTranslatedImage(translation.TranslatedImageData);

            if (persistHistory && _currentHistory is null)
            {
                _currentHistory = AddHistoryEntry(_sourceImageData);
            }

            if (persistHistory && _currentHistory is not null)
            {
                _currentHistory.SourceText = document.Text;
                _currentHistory.TranslatedText = translation.FullText;
                _currentHistory.SourceLanguage = _settings.SourceLanguage;
                _currentHistory.TargetLanguage = _settings.TargetLanguage;
                if (translation.TranslatedImageData is not null)
                {
                    _currentHistory.TranslatedImagePath = HistoryService.SaveCapture(
                        translation.TranslatedImageData,
                        "translated");
                }

                SaveHistory();
                HistoryList.Items.Refresh();
            }

            if (_settings.CopyTranslationAfterCapture && !string.IsNullOrWhiteSpace(translation.FullText))
            {
                Clipboard.SetText(translation.FullText);
            }

            if (_settings.PinTranslatedImageAfterCapture && translation.TranslatedImageData is not null)
            {
                _pinService.Pin(translation.TranslatedImageData);
            }

            ImageTabs.SelectedIndex = translation.TranslatedImageData is null ? 0 : 1;
            SetStatus(document.Lines.Count == 0 ? "没有识别到文字" : $"已翻译 {document.Lines.Count} 行文字");
        }
        catch (OperationCanceledException)
        {
            SetStatus("操作已取消");
        }
        catch (Exception ex)
        {
            ShowError("翻译失败", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    public Task TranslateLoadedImageAsync(bool persistHistory = true) => TranslateCurrentImageAsync(persistHistory);

    private async void TranslateTextButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OcrTextBox.Text))
        {
            SetStatus("OCR 文本为空", true);
            return;
        }

        SyncSettingsFromUi();
        SetBusy(true, "正在翻译文本...");
        try
        {
            var service = new TranslationServiceFactory(_settings).Create();
            TranslationTextBox.Text = await service.TranslateAsync(
                OcrTextBox.Text,
                _settings.SourceLanguage,
                _settings.TargetLanguage);
            SetStatus("文本翻译完成");
        }
        catch (Exception ex)
        {
            ShowError("翻译失败", ex);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OpenImageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp|所有文件|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            LoadImageFile(dialog.FileName);
        }
        catch (Exception ex)
        {
            ShowError("无法打开图片", ex);
        }
    }

    public void LoadImageFile(string fileName, bool addToHistory = true)
    {
        var data = File.ReadAllBytes(fileName);
        var image = ImageService.ToBitmapImage(data);
        LoadSourceImage(data, image.PixelWidth, image.PixelHeight);
        OcrTextBox.Clear();
        TranslationTextBox.Clear();
        SetTranslatedImage(null);
        _currentHistory = addToHistory ? AddHistoryEntry(data) : null;
        MainTabs.SelectedIndex = 0;
        SetStatus(Path.GetFileName(fileName));
    }

    private void SaveImageButton_Click(object sender, RoutedEventArgs e)
    {
        var data = ImageTabs.SelectedIndex == 1 ? _translatedImageData : _sourceImageData;
        if (data is null)
        {
            SetStatus("当前没有可保存的图片", true);
            return;
        }

        SaveImageData(data);
    }

    private bool SaveImageData(byte[] data)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "PNG 图片|*.png",
            FileName = $"SnipTrans-{DateTime.Now:yyyyMMdd-HHmmss}.png"
        };
        var accepted = IsVisible ? dialog.ShowDialog(this) : dialog.ShowDialog();
        if (accepted == true)
        {
            File.WriteAllBytes(dialog.FileName, data);
            SetStatus($"已保存到 {dialog.FileName}");
            return true;
        }

        SetStatus("已取消保存");
        return false;
    }

    private static void CopyImageToClipboard(byte[] data)
    {
        Clipboard.SetImage(ImageService.ToBitmapImage(data));
    }

    private void EditCapturedImage(byte[] data, ShareX.ImageEditor.Core.Annotations.EditorTool? initialTool = null)
    {
        try
        {
            using var source = SKBitmap.Decode(data);
            if (source is null)
            {
                SetStatus("无法打开图片编辑器", true);
                return;
            }

            var options = new ImageEditorOptions
            {
                ShowExitConfirmation = false,
                ZoomToFitOnOpen = true,
                AutoCloseEditorOnTask = true,
                LastUsedAnnotationTool = initialTool ?? ShareX.ImageEditor.Core.Annotations.EditorTool.Select
            };
            using var edited = ImageEditorIntegration.ShowEditorDialog(source, options, taskMode: true);
            if (edited is null)
            {
                SetStatus("已取消编辑");
                return;
            }

            using var encoded = edited.Encode(SKEncodedImageFormat.Png, 100);
            var editedData = encoded.ToArray();
            LoadSourceImage(editedData, edited.Width, edited.Height);
            OcrTextBox.Clear();
            TranslationTextBox.Clear();
            SetTranslatedImage(null);
            if (_currentHistory is not null)
            {
                _currentHistory.SourceImagePath = HistoryService.SaveCapture(editedData, "source");
                _currentHistory.SourceText = string.Empty;
                _currentHistory.TranslatedText = string.Empty;
                _currentHistory.TranslatedImagePath = null;
                SaveHistory();
            }

            SetStatus("编辑已应用");
        }
        catch (Exception ex)
        {
            ShowError("编辑图片失败", ex);
        }
    }

    private void PinSourceButton_Click(object sender, RoutedEventArgs e) => PinImage(_sourceImageData, "没有可贴出的原图");

    private void PinTranslatedButton_Click(object sender, RoutedEventArgs e) => PinImage(_translatedImageData, "没有可贴出的译图");

    private void ClosePinsButton_Click(object sender, RoutedEventArgs e)
    {
        _pinService.CloseAll();
        SetStatus("已关闭全部贴图");
    }

    private void PinClipboardButton_Click(object sender, RoutedEventArgs e) => PinClipboardImage();

    public void PinClipboardFromTray() => PinClipboardImage();

    private void PinClipboardImage()
    {
        try
        {
            if (!Clipboard.ContainsImage())
            {
                SetStatus("剪贴板中没有图片", true);
                return;
            }

            var image = Clipboard.GetImage();
            if (image is null)
            {
                return;
            }

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            _pinService.Pin(stream.ToArray());
            SetStatus("已贴出剪贴板图片");
        }
        catch (Exception ex)
        {
            ShowError("贴图失败", ex);
        }
    }

    private void PinImage(byte[]? data, string emptyMessage)
    {
        if (data is null)
        {
            SetStatus(emptyMessage, true);
            return;
        }

        _pinService.Pin(data);
        SetStatus("图片已置顶");
    }

    private void CopyOcrButton_Click(object sender, RoutedEventArgs e) => CopyText(OcrTextBox.Text, "OCR 文本为空");

    private void CopyTranslationButton_Click(object sender, RoutedEventArgs e) => CopyText(TranslationTextBox.Text, "译文为空");

    private void CopyText(string text, string emptyMessage)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            SetStatus(emptyMessage, true);
            return;
        }

        Clipboard.SetText(text);
        SetStatus("已复制到剪贴板");
    }

    private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (HistoryList.SelectedItem is not CaptureHistoryItem item)
        {
            return;
        }

        try
        {
            var imagePath = !string.IsNullOrWhiteSpace(item.TranslatedImagePath) && File.Exists(item.TranslatedImagePath)
                ? item.TranslatedImagePath
                : item.SourceImagePath;
            if (File.Exists(imagePath))
            {
                HistoryImage.Source = ImageService.ToBitmapImage(File.ReadAllBytes(imagePath));
            }

            HistoryText.Text = string.IsNullOrWhiteSpace(item.TranslatedText) ? item.SourceText : item.TranslatedText;
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private void DeleteHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not CaptureHistoryItem item)
        {
            return;
        }

        _history.Remove(item);
        SaveHistory();
        HistoryImage.Source = null;
        HistoryText.Clear();
        SetStatus("历史记录已删除");
    }

    private void ProviderCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProviderCombo.SelectedValue is TranslationProviderKind provider)
        {
            UpdateProviderSettingsVisibility(provider);
            if (IsLoaded)
            {
                SetStatus($"翻译服务：{TranslationWorkflowService.GetProviderName(provider)}");
            }
        }
    }

    private void UpdateProviderSettingsVisibility(TranslationProviderKind provider)
    {
        var openAiVisibility = provider == TranslationProviderKind.OpenAiCompatible
            ? Visibility.Visible
            : Visibility.Collapsed;
        var deepLVisibility = provider == TranslationProviderKind.DeepL
            ? Visibility.Visible
            : Visibility.Collapsed;
        var baiduVisibility = provider == TranslationProviderKind.Baidu
            ? Visibility.Visible
            : Visibility.Collapsed;

        OpenAiBaseUrlLabel.Visibility = openAiVisibility;
        OpenAiBaseUrlTextBox.Visibility = openAiVisibility;
        OpenAiModelLabel.Visibility = openAiVisibility;
        OpenAiModelTextBox.Visibility = openAiVisibility;
        OpenAiApiKeyLabel.Visibility = openAiVisibility;
        OpenAiApiKeyBox.Visibility = openAiVisibility;
        DeepLApiKeyLabel.Visibility = deepLVisibility;
        DeepLApiKeyBox.Visibility = deepLVisibility;
        BaiduAppIdLabel.Visibility = baiduVisibility;
        BaiduAppIdTextBox.Visibility = baiduVisibility;
        BaiduAppKeyLabel.Visibility = baiduVisibility;
        BaiduAppKeyBox.Visibility = baiduVisibility;
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var previousCaptureHotkey = _settings.CaptureHotkey;
        var previousTranslateHotkey = _settings.TranslateHotkey;
        var previousPinHotkey = _settings.PinClipboardHotkey;
        SyncSettingsFromUi();
        try
        {
            RegisterHotkeys(_settings);
            _settingsService.Save(_settings);
            ThemeService.Apply(_settings.DarkTheme);
            HotkeysChanged?.Invoke(this, EventArgs.Empty);
            SetStatus("设置与快捷键已保存");
        }
        catch (Exception ex)
        {
            _settings.CaptureHotkey = previousCaptureHotkey;
            _settings.TranslateHotkey = previousTranslateHotkey;
            _settings.PinClipboardHotkey = previousPinHotkey;
            LoadHotkeySettingsIntoUi();

            try
            {
                RegisterHotkeys(_settings);
            }
            catch (Exception restoreException)
            {
                Debug.WriteLine(restoreException);
            }

            ShowError("快捷键保存失败", ex);
        }
    }

    private void HotkeyTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is System.Windows.Controls.TextBox textBox)
        {
            textBox.SelectAll();
            SetStatus("请直接按下新快捷键；Backspace 可停用，Esc 取消");
        }
    }

    private void HotkeyTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (sender is not System.Windows.Controls.TextBox textBox)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None)
        {
            return;
        }

        e.Handled = true;
        if (key == Key.Escape)
        {
            Keyboard.ClearFocus();
            SetStatus("快捷键未更改");
            return;
        }
        if (key is Key.Back or Key.Delete)
        {
            textBox.Clear();
            Keyboard.ClearFocus();
            SetStatus("该快捷键将在保存后停用");
            return;
        }

        if (GlobalHotkeyGesture.TryCreate(Keyboard.Modifiers, key, out var gesture, out var error))
        {
            textBox.Text = gesture.DisplayText;
            Keyboard.ClearFocus();
            SetStatus($"快捷键已设为 {gesture.DisplayText}，保存后生效");
        }
        else
        {
            SetStatus(error, true);
        }
    }

    private void ResetHotkeysButton_Click(object sender, RoutedEventArgs e)
    {
        CaptureHotkeyTextBox.Text = AppSettings.DefaultCaptureHotkey;
        TranslateHotkeyTextBox.Text = AppSettings.DefaultTranslateHotkey;
        PinHotkeyTextBox.Text = AppSettings.DefaultPinClipboardHotkey;
        SetStatus("已恢复默认快捷键，保存后生效");
    }

    private void DarkModeCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            ThemeService.Apply(DarkModeCheckBox.IsChecked == true);
            WindowMaterialService.Apply(new WindowInteropHelper(this).Handle, DarkModeCheckBox.IsChecked == true);
        }
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        DarkModeCheckBox.IsChecked = DarkModeCheckBox.IsChecked != true;
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e) => OpenUsageGuide();

    public void OpenUsageGuide()
    {
        try
        {
            DocumentationService.OpenUsageGuide();
            SetStatus("已打开使用说明");
        }
        catch (Exception ex)
        {
            ShowError("无法打开使用说明", ex);
        }
    }

    public void HideToTray()
    {
        ShowInTaskbar = false;
        Hide();
    }

    public void ShowControlCenter()
    {
        ShowInTaskbar = true;
        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Topmost = false;
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        });
    }

    public void RequestExit()
    {
        _allowClose = true;
        Application.Current.Shutdown();
    }

    public void SaveContentScreenshot(string path, double scale = 1)
    {
        if (Content is not FrameworkElement content || content.ActualWidth <= 0 || content.ActualHeight <= 0)
        {
            throw new InvalidOperationException("窗口内容尚未完成布局。");
        }

        content.UpdateLayout();
        var dpi = 96 * scale;
        var width = Math.Max(1, (int)Math.Ceiling(content.ActualWidth * scale));
        var height = Math.Max(1, (int)Math.Ceiling(content.ActualHeight * scale));
        var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(content);

        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? AppContext.BaseDirectory);
        using var stream = File.Create(fullPath);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
    }

    public void PrepareScreenshotLayout(string? tab, bool compact)
    {
        if (compact)
        {
            Width = MinWidth;
            Height = MinHeight;
        }

        MainTabs.SelectedIndex = tab?.ToLowerInvariant() switch
        {
            "history" => 1,
            "settings" => 2,
            _ => 0
        };
        UpdateLayout();
    }

    private void LoadSettingsIntoUi()
    {
        ProviderCombo.SelectedValue = _settings.TranslationProvider;
        SourceLanguageCombo.SelectedValue = _settings.SourceLanguage;
        TargetLanguageCombo.SelectedValue = _settings.TargetLanguage;
        OcrLanguageCombo.SelectedValue = _settings.OcrLanguageTag;
        OpenAiBaseUrlTextBox.Text = _settings.OpenAiBaseUrl;
        OpenAiModelTextBox.Text = _settings.OpenAiModel;
        OpenAiApiKeyBox.Password = _settings.OpenAiApiKey;
        DeepLApiKeyBox.Password = _settings.DeepLApiKey;
        BaiduAppIdTextBox.Text = _settings.BaiduAppId;
        BaiduAppKeyBox.Password = _settings.BaiduAppKey;
        IncludeCursorCheckBox.IsChecked = _settings.IncludeCursor;
        CopyAfterCheckBox.IsChecked = _settings.CopyTranslationAfterCapture;
        PinAfterCheckBox.IsChecked = _settings.PinTranslatedImageAfterCapture;
        DarkModeCheckBox.IsChecked = _settings.DarkTheme;
        StartInTrayCheckBox.IsChecked = _settings.StartInTray;
        LoadHotkeySettingsIntoUi();
    }

    private void LoadHotkeySettingsIntoUi()
    {
        CaptureHotkeyTextBox.Text = _settings.CaptureHotkey;
        TranslateHotkeyTextBox.Text = _settings.TranslateHotkey;
        PinHotkeyTextBox.Text = _settings.PinClipboardHotkey;
    }

    private void SyncSettingsFromUi()
    {
        _settings.TranslationProvider = ProviderCombo.SelectedValue is TranslationProviderKind provider
            ? provider
            : TranslationProviderKind.Microsoft;
        _settings.SourceLanguage = SourceLanguageCombo.SelectedValue as string ?? "auto";
        _settings.TargetLanguage = TargetLanguageCombo.SelectedValue as string ?? "zh-CN";
        _settings.OcrLanguageTag = OcrLanguageCombo.SelectedValue as string ?? "auto";
        _settings.OpenAiBaseUrl = OpenAiBaseUrlTextBox.Text.Trim();
        _settings.OpenAiModel = OpenAiModelTextBox.Text.Trim();
        _settings.OpenAiApiKey = OpenAiApiKeyBox.Password.Trim();
        _settings.DeepLApiKey = DeepLApiKeyBox.Password.Trim();
        _settings.BaiduAppId = BaiduAppIdTextBox.Text.Trim();
        _settings.BaiduAppKey = BaiduAppKeyBox.Password.Trim();
        _settings.IncludeCursor = IncludeCursorCheckBox.IsChecked == true;
        _settings.CopyTranslationAfterCapture = CopyAfterCheckBox.IsChecked == true;
        _settings.PinTranslatedImageAfterCapture = PinAfterCheckBox.IsChecked == true;
        _settings.DarkTheme = DarkModeCheckBox.IsChecked == true;
        _settings.StartInTray = StartInTrayCheckBox.IsChecked == true;
        _settings.CaptureHotkey = CaptureHotkeyTextBox.Text.Trim();
        _settings.TranslateHotkey = TranslateHotkeyTextBox.Text.Trim();
        _settings.PinClipboardHotkey = PinHotkeyTextBox.Text.Trim();
    }

    private void RegisterHotkeys(AppSettings settings)
    {
        GlobalHotkeyService.Validate(settings);
        DisposeHotkeys();

        var service = new GlobalHotkeyService(new WindowInteropHelper(this).Handle, settings);
        service.HotkeyPressed += Hotkeys_HotkeyPressed;
        _hotkeys = service;
    }

    private void DisposeHotkeys()
    {
        if (_hotkeys is null)
        {
            return;
        }

        _hotkeys.HotkeyPressed -= Hotkeys_HotkeyPressed;
        _hotkeys.Dispose();
        _hotkeys = null;
    }

    private void LoadSourceImage(byte[] data, int width, int height)
    {
        _sourceImageData = data;
        SourceImage.Source = ImageService.ToBitmapImage(data);
        EmptySourceText.Visibility = Visibility.Collapsed;
        ImageSizeText.Text = $"{width} × {height}";
        ImageTabs.SelectedIndex = 0;
    }

    private void SetTranslatedImage(byte[]? data)
    {
        _translatedImageData = data;
        TranslatedImage.Source = data is null ? null : ImageService.ToBitmapImage(data);
        EmptyTranslatedText.Visibility = data is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private CaptureHistoryItem AddHistoryEntry(byte[] sourceData)
    {
        var item = new CaptureHistoryItem
        {
            SourceImagePath = HistoryService.SaveCapture(sourceData, "source"),
            SourceLanguage = _settings.SourceLanguage,
            TargetLanguage = _settings.TargetLanguage
        };
        _history.Insert(0, item);
        SaveHistory();
        return item;
    }

    private void SaveHistory() => _historyService.Save(_history, _settings.HistoryLimit);

    private void SetBusy(bool busy, string? message = null)
    {
        _isBusy = busy;
        CaptureButton.IsEnabled = !busy;
        CaptureTranslateButton.IsEnabled = !busy;
        TranslateCurrentButton.IsEnabled = !busy;
        BusyProgress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        if (!string.IsNullOrWhiteSpace(message))
        {
            SetStatus(message);
        }
    }

    private void SetStatus(string message, bool isError = false)
    {
        StatusText.Text = message;
        StatusText.Foreground = (System.Windows.Media.Brush)FindResource(isError ? "WarmBrush" : "TextSecondaryBrush");
    }

    private void ShowError(string title, Exception exception)
    {
        SetStatus(exception.Message, true);
        Debug.WriteLine(exception);
        if (IsVisible && !SuppressDialogs)
        {
            MessageBox.Show(this, exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        else
        {
            TrayNotificationRequested?.Invoke(this, new TrayNotificationEventArgs(title, exception.Message, true));
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _operationCancellation?.Cancel();
        _operationCancellation?.Dispose();
        DisposeHotkeys();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_allowClose)
        {
            return;
        }

        e.Cancel = true;
        HideToTray();
        SetStatus("SnipTrans 正在托盘运行");
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            HideToTray();
        }
    }

    private sealed record LanguageOption(string Name, string Code);
    private sealed record TranslationProviderOption(string Name, TranslationProviderKind Value);
}
