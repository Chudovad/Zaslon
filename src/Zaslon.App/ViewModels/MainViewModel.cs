using CommunityToolkit.Mvvm.ComponentModel;
using Zaslon.App.Services;
using Zaslon.Domain.Protection;

namespace Zaslon.App.ViewModels;

internal sealed partial class MainViewModel : ObservableObject
{
    private readonly IServiceClient _client;

    public MainViewModel(IServiceClient client, IAutostart? autostart, ClaudeBackupViewModel claudeBackup)
    {
        _client = client;
        Setup = new SetupViewModel(client);
        Status = new StatusViewModel(client);
        Programs = new ProgramsViewModel(client);
        Allowed = new AllowedViewModel(client);
        Settings = new SettingsViewModel(client, autostart, claudeBackup);
        Journal = new JournalViewModel(client);
        client.StatusChanged += Update;
    }

    public SetupViewModel Setup { get; }

    public StatusViewModel Status { get; }

    public ProgramsViewModel Programs { get; }

    public AllowedViewModel Allowed { get; }

    public SettingsViewModel Settings { get; }

    public JournalViewModel Journal { get; }

    /// <summary>The first-run setup takes the place of sections.</summary>
    [ObservableProperty]
    public partial bool IsSetup { get; private set; }

    private void Update() => IsSetup = _client.Status is { } status ? status.Mode == ProtectionMode.NotConfigured : IsSetup;
}
