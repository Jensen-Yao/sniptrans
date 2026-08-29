using System.Drawing;
using System.Windows.Forms;
using SnipTrans.App;

namespace SnipTrans.Services;

public sealed class TrayService : IDisposable
{
    private readonly MainWindow _window;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _captureItem;
    private readonly ToolStripMenuItem _translateItem;
    private readonly ToolStripMenuItem _pinItem;

    public TrayService(MainWindow window)
    {
        _window = window;

        var menu = new ContextMenuStrip();
        _captureItem = new ToolStripMenuItem { Font = new Font(menu.Font, FontStyle.Bold) };
        _captureItem.Click += (_, _) => RunOnUi(() => _ = _window.ExecuteCaptureAsync(translate: false));
        menu.Items.Add(_captureItem);

        _translateItem = new ToolStripMenuItem();
        _translateItem.Click += (_, _) => RunOnUi(() => _ = _window.ExecuteCaptureAsync(translate: true));
        menu.Items.Add(_translateItem);

        _pinItem = new ToolStripMenuItem();
        _pinItem.Click += (_, _) => RunOnUi(_window.PinClipboardFromTray);
        menu.Items.Add(_pinItem);
        menu.Items.Add(new ToolStripSeparator());

        var openItem = new ToolStripMenuItem("打开控制中心");
        openItem.Click += (_, _) => RunOnUi(_window.ShowControlCenter);
        menu.Items.Add(openItem);

        var helpItem = new ToolStripMenuItem("使用说明");
        helpItem.Click += (_, _) => RunOnUi(_window.OpenUsageGuide);
        menu.Items.Add(helpItem);
        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("退出 SnipTrans");
        exitItem.Click += (_, _) => RunOnUi(_window.RequestExit);
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Text = "SnipTrans",
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? string.Empty) ?? SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => RunOnUi(_window.ShowControlCenter);
        _window.TrayNotificationRequested += Window_TrayNotificationRequested;
        _window.HotkeysChanged += Window_HotkeysChanged;
        UpdateHotkeyLabels();
    }

    public void ShowStartupTip()
    {
        _notifyIcon.BalloonTipTitle = "SnipTrans 已就绪";
        _notifyIcon.BalloonTipText = $"{_window.CaptureHotkeyDisplay} 截图菜单";
        _notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
        _notifyIcon.ShowBalloonTip(2200);
    }

    private void Window_TrayNotificationRequested(object? sender, TrayNotificationEventArgs e)
    {
        _notifyIcon.BalloonTipTitle = e.Title;
        _notifyIcon.BalloonTipText = e.Message;
        _notifyIcon.BalloonTipIcon = e.IsError ? ToolTipIcon.Error : ToolTipIcon.Info;
        _notifyIcon.ShowBalloonTip(3200);
    }

    private void Window_HotkeysChanged(object? sender, EventArgs e) => UpdateHotkeyLabels();

    private void UpdateHotkeyLabels()
    {
        _captureItem.Text = FormatMenuText("截图菜单", _window.CaptureHotkeyDisplay);
        _translateItem.Text = FormatMenuText("截图翻译", _window.TranslateHotkeyDisplay);
        _pinItem.Text = FormatMenuText("贴出剪贴板", _window.PinClipboardHotkeyDisplay);
    }

    private static string FormatMenuText(string label, string hotkey) =>
        string.IsNullOrWhiteSpace(hotkey) ? label : $"{label}\t{hotkey}";

    private static void RunOnUi(Action action) => Application.Current.Dispatcher.BeginInvoke(action);

    public void Dispose()
    {
        _window.TrayNotificationRequested -= Window_TrayNotificationRequested;
        _window.HotkeysChanged -= Window_HotkeysChanged;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}

public sealed record TrayNotificationEventArgs(string Title, string Message, bool IsError);
