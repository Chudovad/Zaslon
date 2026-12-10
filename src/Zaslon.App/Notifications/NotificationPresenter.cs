using Avalonia.Threading;

namespace Zaslon.App.Notifications;

/// <summary>
/// Shows one notification at a time; a newer one replaces it.
/// It goes away by itself, but not while the pointer is over it.
/// </summary>
internal sealed class NotificationPresenter
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(8);

    private readonly Action _open;
    private readonly DispatcherTimer _timer = new() { Interval = Duration };
    private NotificationWindow? _window;

    public NotificationPresenter(Action open)
    {
        _open = open;
        _timer.Tick += (_, _) => Close();
    }

    public void Show(Notification notification)
    {
        Close();
        _window = new NotificationWindow { DataContext = notification };
        _window.Pressed += OnPressed;
        _window.Dismissed += Close;
        _window.PointerEntered += (_, _) => _timer.Stop();
        _window.PointerExited += (_, _) => _timer.Start();
        _window.Show();
        _timer.Start();
    }

    private void OnPressed()
    {
        Close();
        _open();
    }

    private void Close()
    {
        _timer.Stop();
        _window?.Close();
        _window = null;
    }
}
