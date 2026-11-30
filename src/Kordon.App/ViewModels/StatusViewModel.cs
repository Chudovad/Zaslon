using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kordon.App.Services;
using Kordon.App.Texts;
using Kordon.Contracts;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.App.ViewModels;

internal sealed partial class StatusViewModel : ObservableObject
{
    private readonly IServiceClient _client;

    public StatusViewModel(IServiceClient client)
    {
        _client = client;
        client.StatusChanged += Update;
        client.SettingsChanged += Update;
        Update();
    }

    public IReadOnlyList<PauseOption> PauseOptions => PauseOption.All;

    [ObservableProperty]
    public partial StatusSummary Summary { get; private set; } = StatusTexts.Summarize(null);

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand))]
    public partial bool IsConnected { get; private set; }

    [ObservableProperty]
    public partial bool CanPause { get; private set; }

    [ObservableProperty]
    public partial bool CanActivate { get; private set; }

    [ObservableProperty]
    public partial string V4 { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string V6 { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Services { get; private set; } = string.Empty;

    /// <summary>Where the firewall lets programs go.</summary>
    [ObservableProperty]
    public partial string Exit { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Programs { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string? FirewallError { get; private set; }

    [ObservableProperty]
    public partial string? Error { get; private set; }

    private void Update()
    {
        var status = _client.Status;
        Summary = StatusTexts.Summarize(status);
        IsConnected = status is not null;
        CanPause = status?.Mode is ProtectionMode.Active;
        CanActivate = status?.Mode is ProtectionMode.Paused or ProtectionMode.Off;
        V4 = StatusTexts.FormatAddress(status?.V4Address, status?.V4Country);
        V6 = status is { V4Address: not null, V6Address: null }
            ? "нет"
            : StatusTexts.FormatAddress(status?.V6Address, status?.V6Country);
        Services = status is { Services.Count: > 0 } ? string.Join('\n', status.Services) : "не проверялись";
        Exit = DescribeExit(_client.Settings);
        Programs = DescribePrograms(status);
        FirewallError = status?.FirewallError;
    }

    private static string DescribeExit(KordonSettings? settings) => settings switch
    {
        null or { IsConfirmed: false } => "не настроен",
        { Adapters.Count: 0 } => "только системный прокси, без него интернета у программ нет",
        _ => string.Join(", ", settings.Adapters.Select(adapter => adapter.Name)),
    };

    private static string DescribePrograms(ProtectionStatus? status)
    {
        var names = status is { RunningPrograms.Count: > 0 } ? string.Join(", ", status.RunningPrograms) : "не запущены";
        return status is { FrozenProcessCount: > 0 and var count } ? $"{names}. Заморожено процессов: {count}" : names;
    }

    [RelayCommand(CanExecute = nameof(IsConnected))]
    private Task CheckAsync() => SendAsync(new CheckNowMessage());

    [RelayCommand]
    private Task ActivateAsync() => SendAsync(new ActivateMessage());

    [RelayCommand]
    private Task PauseAsync(PauseOption option) => SendAsync(new PauseMessage(option.Minutes));

    private async Task SendAsync(ClientMessage message) => Error = await _client.SendAsync(message);
}
