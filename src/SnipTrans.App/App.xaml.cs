using System.Threading;
using System.Windows;
using System.Windows.Threading;
using SnipTrans.Services;

namespace SnipTrans.App;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "SnipTrans.SingleInstance";
    private const string ActivationEventName = "SnipTrans.Activate";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _activationEvent;
    private Thread? _activationThread;
    private bool _ownsSingleInstanceMutex;
    private volatile bool _isExiting;
    private AvaloniaHostService? _avaloniaHost;
    private TrayService? _trayService;

    protected override void OnStartup(StartupEventArgs e)
    {
        var screenshotPath = GetArgumentValue(e.Args, "--screenshot");
        var actionBarScreenshotPath = GetArgumentValue(e.Args, "--screenshot-actionbar");
        var imagePath = GetArgumentValue(e.Args, "--image");
        var screenshotTab = GetArgumentValue(e.Args, "--tab");
        var translateImage = e.Args.Any(argument =>
            string.Equals(argument, "--translate", StringComparison.OrdinalIgnoreCase));
        var compactWindow = e.Args.Any(argument =>
            string.Equals(argument, "--compact", StringComparison.OrdinalIgnoreCase));
        var screenshotScale = double.TryParse(
            GetArgumentValue(e.Args, "--screenshot-scale"),
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsedScale)
            ? Math.Clamp(parsedScale, 1, 3)
            : 1;
        var forceDarkTheme = e.Args.Any(argument =>
            string.Equals(argument, "--dark", StringComparison.OrdinalIgnoreCase));
        var showControlCenter = e.Args.Any(argument =>
            string.Equals(argument, "--show", StringComparison.OrdinalIgnoreCase)) ||
            screenshotPath is not null ||
            actionBarScreenshotPath is not null;

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out var createdNew);
        _ownsSingleInstanceMutex = createdNew;
        if (!createdNew)
        {
            try
            {
                using var activationEvent = EventWaitHandle.OpenExisting(ActivationEventName);
                activationEvent.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // The first instance is still starting. A later launch can activate it.
            }

            _singleInstanceMutex.Dispose();
            _singleInstanceMutex = null;
            Shutdown();
            return;
        }

        _activationEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationEventName);

        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        try
        {
            _avaloniaHost = new AvaloniaHostService();
            _avaloniaHost.Start();

            var window = new MainWindow();
            window.SuppressDialogs = screenshotPath is not null;
            MainWindow = window;
            window.Show();
            StartActivationListener(window);

            if (forceDarkTheme)
            {
                ThemeService.Apply(true);
            }

            _trayService = new TrayService(window);
            if (new SettingsService().Load().StartInTray && !showControlCenter)
            {
                window.HideToTray();
                _trayService.ShowStartupTip();
            }

            if (actionBarScreenshotPath is not null)
            {
                window.Dispatcher.BeginInvoke(async () =>
                {
                    window.HideToTray();
                    var actionWindow = new CaptureActionWindow();
                    actionWindow.Show();
                    await Task.Delay(350);
                    actionWindow.SaveContentScreenshot(actionBarScreenshotPath, screenshotScale);
                    actionWindow.Close();
                    window.RequestExit();
                }, DispatcherPriority.ApplicationIdle);
            }
            else if (screenshotPath is not null)
            {
                window.Dispatcher.BeginInvoke(async () =>
                {
                    if (imagePath is not null)
                    {
                        window.LoadImageFile(imagePath, addToHistory: false);
                        if (translateImage)
                        {
                            await window.TranslateLoadedImageAsync(persistHistory: false);
                        }
                    }

                    window.PrepareScreenshotLayout(screenshotTab, compactWindow);
                    await Task.Delay(350);
                    window.SaveContentScreenshot(screenshotPath, screenshotScale);
                    window.RequestExit();
                }, DispatcherPriority.ApplicationIdle);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"SnipTrans 启动失败：\n{ex.Message}", "SnipTrans", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void StartActivationListener(MainWindow window)
    {
        _activationThread = new Thread(() =>
        {
            while (!_isExiting)
            {
                if (_activationEvent?.WaitOne(TimeSpan.FromMilliseconds(500)) == true && !_isExiting)
                {
                    Dispatcher.BeginInvoke(window.ShowControlCenter);
                }
            }
        })
        {
            IsBackground = true,
            Name = "SnipTrans.Activation"
        };
        _activationThread.Start();
    }

    private static string? GetArgumentValue(IReadOnlyList<string> arguments, string name)
    {
        for (var index = 0; index < arguments.Count - 1; index++)
        {
            if (string.Equals(arguments[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return arguments[index + 1];
            }
        }

        return null;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _isExiting = true;
        _activationEvent?.Set();
        if (_activationThread is { IsAlive: true })
        {
            _activationThread.Join(TimeSpan.FromSeconds(1));
        }
        _activationEvent?.Dispose();
        _trayService?.Dispose();
        _avaloniaHost?.Dispose();
        if (_ownsSingleInstanceMutex)
        {
            _singleInstanceMutex?.ReleaseMutex();
        }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
