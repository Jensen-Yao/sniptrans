using SnipTrans.Models;
using SnipTrans.Services;
using ShareX.ImageEditor.Core.Annotations;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace SnipTrans.App;

public partial class CaptureActionWindow : Window
{
    private const double ToolbarWidth = 520;
    private const double ToolbarHeight = 65;
    private const double WindowPadding = 16;

    private readonly CaptureResult? _capture;

    public CaptureAction SelectedAction { get; private set; } = CaptureAction.Cancel;

    public EditorTool? SelectedEditTool { get; private set; }

    public CaptureActionWindow()
    {
        InitializeComponent();
    }

    public CaptureActionWindow(CaptureResult capture) : this()
    {
        _capture = capture;
        PreviewImage.Source = ImageService.ToBitmapImage(capture.ImageData);
        PreviewFrame.Visibility = Visibility.Visible;
        DimensionText.Text = $"{capture.Width} × {capture.Height}";
        DimensionBadge.Visibility = Visibility.Visible;
        SizeToContent = SizeToContent.Manual;
        PreviewFrame.Width = Math.Max(1, capture.Width);
        PreviewFrame.Height = Math.Max(1, capture.Height);
        Width = Math.Max(1, Math.Max(capture.Width, ToolbarWidth + WindowPadding));
        Height = Math.Max(1, capture.Height + ToolbarHeight + WindowPadding);
        SourceInitialized += Window_SourceInitialized;
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        if (_capture is null)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        SetWindowPos(
            handle,
            new IntPtr(-1),
            _capture.ScreenX,
            _capture.ScreenY,
            (int)Math.Ceiling(Math.Max(_capture.Width, ToolbarWidth + WindowPadding)),
            (int)Math.Ceiling(_capture.Height + ToolbarHeight + WindowPadding),
            0x0010);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_capture is null)
        {
            PositionNearCursor();
        }
        // The host window is widened for small captures so the toolbar keeps a stable size.

        Activate();
        Focus();
        Keyboard.Focus(CopyButton);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private void PositionNearCursor()
    {
        var cursor = Forms.Cursor.Position;
        var workingArea = Forms.Screen.FromPoint(cursor).WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        var widthPixels = ActualWidth * dpi.DpiScaleX;
        var heightPixels = ActualHeight * dpi.DpiScaleY;
        var margin = 10 * dpi.DpiScaleX;

        var leftPixels = Math.Clamp(
            cursor.X - widthPixels / 2,
            workingArea.Left + margin,
            workingArea.Right - widthPixels - margin);
        var topPixels = cursor.Y + 18 * dpi.DpiScaleY;
        if (topPixels + heightPixels > workingArea.Bottom - margin)
        {
            topPixels = cursor.Y - heightPixels - 18 * dpi.DpiScaleY;
        }

        Left = leftPixels / dpi.DpiScaleX;
        Top = Math.Max(workingArea.Top + margin, topPixels) / dpi.DpiScaleY;
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var action = key switch
        {
            Key.Enter => CaptureAction.Copy,
            Key.C when Keyboard.Modifiers.HasFlag(ModifierKeys.Control) => CaptureAction.Copy,
            Key.E => CaptureAction.Edit,
            Key.T => CaptureAction.Translate,
            Key.P => CaptureAction.Pin,
            Key.S => CaptureAction.Save,
            Key.W => CaptureAction.OpenWorkbench,
            Key.Escape => CaptureAction.Cancel,
            _ => (CaptureAction?)null
        };

        if (action is not null)
        {
            e.Handled = true;
            Complete(action.Value);
        }
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Copy);

    private void RectangleButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Rectangle);

    private void EllipseButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Ellipse);

    private void ArrowButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Arrow);

    private void FreehandButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Freehand);

    private void PixelateButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Pixelate);

    private void TextButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Text);

    private void EmojiButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Edit, EditorTool.Emoji);

    private void TranslateButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Translate);

    private void PinButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Pin);

    private void SaveButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Save);

    private void WorkbenchButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.OpenWorkbench);

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Cancel);

    private void Complete(CaptureAction action, EditorTool? editTool = null)
    {
        SelectedAction = action;
        SelectedEditTool = editTool;
        Close();
    }

    public void SaveContentScreenshot(string path, double scale = 1)
    {
        if (Content is not FrameworkElement content || content.ActualWidth <= 0 || content.ActualHeight <= 0)
        {
            throw new InvalidOperationException("截图预览尚未完成布局。");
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

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);
}
