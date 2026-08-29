using ShareX.AvaloniaUI.Integration;

namespace SnipTrans.Services;

public sealed class AvaloniaHostService : IDisposable
{
    private readonly ManualResetEventSlim _ready = new(false);
    private Thread? _thread;
    private Exception? _startupException;

    public void Start()
    {
        if (_thread is not null)
        {
            return;
        }

        _thread = new Thread(() =>
        {
            try
            {
                AvaloniaBootstrapper.Initialize(
                    [],
                    () =>
                    {
                        _ready.Set();
                        return Task.CompletedTask;
                    },
                    () => { });
                AvaloniaBootstrapper.Run();
            }
            catch (Exception ex)
            {
                _startupException = ex;
                _ready.Set();
            }
        })
        {
            IsBackground = true,
            Name = "SnipTrans.ShareX.UI"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();

        if (!_ready.Wait(TimeSpan.FromSeconds(15)))
        {
            throw new TimeoutException("ShareX 捕获界面初始化超时。");
        }

        if (_startupException is not null)
        {
            throw new InvalidOperationException("ShareX 捕获界面初始化失败。", _startupException);
        }
    }

    public void Dispose()
    {
        AvaloniaBootstrapper.Shutdown();
        if (_thread is { IsAlive: true })
        {
            _thread.Join(TimeSpan.FromSeconds(3));
        }
        _ready.Dispose();
    }
}
