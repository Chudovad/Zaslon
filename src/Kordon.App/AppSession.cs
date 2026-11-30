using Avalonia.Controls.ApplicationLifetimes;
using Kordon.App.Notifications;
using Kordon.App.Services;
using Kordon.App.Texts;
using Kordon.App.Tray;
using Kordon.App.ViewModels;
using Kordon.App.Views;
using Kordon.Contracts;
using Kordon.Domain.Protection;

namespace Kordon.App;

/// <summary>Connects the window, the tray icon and notifications. Lives on the interface thread.</summary>
internal sealed class AppSession
{
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly ServiceClient _client;
    private readonly SingleInstance _instance;
    private readonly MainWindow _window;
    private readonly TrayPresenter _tray;
    private readonly NotificationPolicy _notificationPolicy = new(TimeProvider.System);
    private readonly NotificationPresenter _notifications;
    private readonly CancellationTokenSource _closing = new();
    private bool _isActivationChecked;
    private bool _isSetupShown;

    public AppSession(IClassicDesktopStyleApplicationLifetime desktop, ServiceClient client, SingleInstance instance)
    {
        _desktop = desktop;
        _client = client;
        _instance = instance;
        _window = new MainWindow { DataContext = new MainViewModel(client, CreateAutostart()) };
        _notifications = new NotificationPresenter(ShowWindow);
        _tray = new TrayPresenter(client, ShowWindow, ExitAsync);
        client.StatusChanged += OnStatusChanged;
        desktop.Exit += (_, _) => _closing.Cancel();
    }

    public void Start(bool showWindow)
    {
        _ = _client.RunAsync(_closing.Token);
        _ = _instance.ListenAsync(ShowWindow, _closing.Token);
        if (showWindow)
        {
            ShowWindow();
        }
    }

    private static WindowsAutostart? CreateAutostart() =>
        OperatingSystem.IsWindows() ? new WindowsAutostart(AppProfile.Name) : null;

    private void ShowWindow() => _window.ShowInFront();

    private void OnStatusChanged()
    {
        _window.Icon = StatusIcons.Get(StatusTexts.Summarize(_client.Status).Indicator);
        EndOffState();
        if (_client.Status?.Mode == ProtectionMode.NotConfigured)
        {
            ShowWindowOnce();
        }

        if (_notificationPolicy.Update(_client.Status) is { } notification)
        {
            _notifications.Show(notification);
        }
    }

    /// <summary>After "Exit" protection stays off until the app starts again, that is until now.</summary>
    private void EndOffState()
    {
        if (_isActivationChecked || _client.Status is not { } status)
        {
            return;
        }

        _isActivationChecked = true;
        if (status.Mode == ProtectionMode.Off)
        {
            _ = _client.SendAsync(new ActivateMessage());
        }
    }

    private void ShowWindowOnce()
    {
        if (!_isSetupShown)
        {
            _isSetupShown = true;
            ShowWindow();
        }
    }

    private async Task ExitAsync()
    {
        var error = await _client.SendAsync(new TurnOffMessage());
        if (error is null || await ExitFailureWindow.AskAsync(error))
        {
            _window.CloseForGood();
            _tray.Dispose();
            _desktop.Shutdown();
        }
    }
}
