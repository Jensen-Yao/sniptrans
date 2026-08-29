using SnipTrans.Models;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace SnipTrans.App;

public partial class CaptureActionWindow : Window
{
    public CaptureAction SelectedAction { get; private set; } = CaptureAction.Cancel;

    public CaptureActionWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        PositionNearCursor();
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

    private void TranslateButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Translate);

    private void PinButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Pin);

    private void SaveButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Save);

    private void WorkbenchButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.OpenWorkbench);

    private void CancelButton_Click(object sender, RoutedEventArgs e) => Complete(CaptureAction.Cancel);

    private void Complete(CaptureAction action)
    {
        SelectedAction = action;
        Close();
    }

    public void SaveContentScreenshot(string path, double scale = 1)
    {
        if (Content is not FrameworkElement content || content.ActualWidth <= 0 || content.ActualHeight <= 0)
        {
            throw new InvalidOperationException("截图操作栏尚未完成布局。");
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
}
