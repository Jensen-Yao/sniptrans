using System.Drawing;
using System.Windows.Forms;
using SnipTrans.App;

namespace SnipTrans.Services;

public sealed class TrayService : IDisposable
{
    private readonly MainWindow _window;
    private readonly NotifyIcon _notifyIcon;

    public TrayService(MainWindow window)
    {
        _window = window;

        var menu = new ContextMenuStrip();
        var translateItem = new ToolStripMenuItem("截图翻译\tCtrl+Shift+2") { Font = new Font(menu.Font, FontStyle.Bold) };
        translateItem.Click += (_, _) => RunOnUi(() => _ = _window.ExecuteCaptureAsync(translate: true));
        menu.Items.Add(translateItem);

        var captureItem = new ToolStripMenuItem("区域截图\tCtrl+Shift+1");
        captureItem.Click += (_, _) => RunOnUi(() => _ = _window.ExecuteCaptureAsync(translate: false));
        menu.Items.Add(captureItem);

        var pinItem = new ToolStripMenuItem("贴出剪贴板\tCtrl+Shift+3");
        pinItem.Click += (_, _) => RunOnUi(_window.PinClipboardFromTray);
        menu.Items.Add(pinItem);
        menu.Items.Add(new ToolStripSeparator());

        var openItem = new ToolStripMenuItem("打开控制中心");
        openItem.Click += (_, _) => RunOnUi(_window.ShowControlCenter);
        menu.Items.Add(openItem);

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
    }

    public void ShowStartupTip()
    {
        _notifyIcon.BalloonTipTitle = "SnipTrans 已就绪";
        _notifyIcon.BalloonTipText = "Ctrl+Shift+2 截图翻译";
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

    private static void RunOnUi(Action action) => Application.Current.Dispatcher.BeginInvoke(action);

    public void Dispose()
    {
        _window.TrayNotificationRequested -= Window_TrayNotificationRequested;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}

public sealed record TrayNotificationEventArgs(string Title, string Message, bool IsError);
