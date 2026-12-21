using Avalonia.Controls.ApplicationLifetimes;
using Zaslon.App.ClaudeData;
using Zaslon.App.Notifications;
using Zaslon.App.Services;
using Zaslon.App.Texts;
using Zaslon.App.Tray;
using Zaslon.App.ViewModels;
using Zaslon.App.Views;
using Zaslon.Contracts;
using Zaslon.Domain.Protection;

namespace Zaslon.App;

/// <summary>Connects the window, the tray icon and notifications. Lives on the interface thread.</summary>
internal sealed class AppSession
{
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly ServiceClient _client;
    private readonly ISingleInstance _instance;
    private readonly MainWindow _window;
    private readonly TrayPresenter _tray;
    private readonly NotificationPolicy _notificationPolicy = new(TimeProvider.System);
    private readonly NotificationPresenter _notifications;
    private readonly CancellationTokenSource _closing = new();
    private readonly ClaudeBackup _claudeBackup = new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppProfile.Service.Name, "claude-backup.json"),
        new ClaudeExporter(ClaudeLocations.Current));
    private bool _isActivationChecked;
    private bool _isSetupShown;

    public AppSession(IClassicDesktopStyleApplicationLifetime desktop, ServiceClient client, ISingleInstance instance)
    {
        _desktop = desktop;
        _client = client;
        _instance = instance;
        _window = new MainWindow { DataContext = new MainViewModel(client, CreateAutostart(), new ClaudeBackupViewModel(_claudeBackup)) };
        _notifications = new NotificationPresenter(ShowWindow);
        _tray = new TrayPresenter(client, ShowWindow, ExitAsync);
        client.StatusChanged += OnStatusChanged;
        desktop.Exit += (_, _) => _closing.Cancel();
    }

    public void Start(bool showWindow)
    {
        _ = _client.RunAsync(_closing.Token);
        _ = _instance.ListenAsync(ShowWindow, _closing.Token);
        _ = _claudeBackup.RunAsync(_closing.Token);
        if (showWindow)
        {
            ShowWindow();
        }
    }

    private static IAutostart? CreateAutostart()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsAutostart();
        }

        return OperatingSystem.IsMacOS() ? new MacAutostart() : null;
    }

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
