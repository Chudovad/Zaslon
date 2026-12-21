using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;
using Zaslon.App.Services;
using Zaslon.App.Texts;
using Zaslon.Contracts;
using Zaslon.Domain.Protection;

namespace Zaslon.App.Tray;

/// <summary>The icon shows the state by colour; its menu repeats the main actions of the window.</summary>
internal sealed class TrayPresenter : IDisposable
{
    private readonly IServiceClient _client;
    private readonly NativeMenuItem _state = new() { IsEnabled = false };
    private readonly NativeMenuItem _resume;
    private readonly NativeMenuItem _pause;
    private readonly NativeMenuItem _check;
    private readonly TrayIcon _tray;

    public TrayPresenter(IServiceClient client, Action open, Func<Task> exitAsync)
    {
        _client = client;
        _resume = CreateItem("Включить защиту", new ActivateMessage());
        _pause = new NativeMenuItem("Пауза") { Menu = CreatePauseMenu() };
        _check = CreateItem("Проверить сейчас", new CheckNowMessage());
        _tray = new TrayIcon
        {
            Command = new RelayCommand(open),
            Menu =
            [
                _state,
                new NativeMenuItemSeparator(),
                new NativeMenuItem("Открыть") { Command = new RelayCommand(open) },
                _check,
                _pause,
                _resume,
                new NativeMenuItemSeparator(),
                new NativeMenuItem("Выход") { Command = new AsyncRelayCommand(exitAsync) },
            ],
        };

        client.StatusChanged += Update;
        Update();
        TrayIcon.SetIcons(Avalonia.Application.Current!, [_tray]);
        if (OperatingSystem.IsWindows())
        {
            WindowsTrayMenu.Attach(_tray.Menu);
        }
    }

    public void Dispose()
    {
        _client.StatusChanged -= Update;
        if (OperatingSystem.IsWindows())
        {
            WindowsTrayMenu.Detach();
        }

        _tray.Dispose();
    }

    private NativeMenu CreatePauseMenu()
    {
        var menu = new NativeMenu();
        foreach (var option in PauseOption.All)
        {
            menu.Add(CreateItem(option.Name, new PauseMessage(option.Minutes)));
        }

        return menu;
    }

    private NativeMenuItem CreateItem(string header, ClientMessage message) =>
        new(header) { Command = new AsyncRelayCommand(() => _client.SendAsync(message)) };

    private void Update()
    {
        var status = _client.Status;
        var summary = StatusTexts.Summarize(status);
        _state.Header = summary.Title;
        _resume.IsVisible = status?.Mode is ProtectionMode.Paused or ProtectionMode.Off;
        _pause.IsVisible = status?.Mode is ProtectionMode.Active or ProtectionMode.Paused;
        _check.IsEnabled = status is not null;
        _tray.Icon = StatusIcons.Get(summary.Indicator);
        _tray.ToolTipText = $"{AppProfile.Name}: {summary.Title}";
    }
}
