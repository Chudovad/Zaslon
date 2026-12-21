using CommunityToolkit.Mvvm.ComponentModel;
using Zaslon.App.Services;
using Zaslon.Contracts;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

internal sealed partial class SettingsViewModel : SettingsPageViewModel
{
    private readonly IAutostart? _autostart;

    /// <param name="autostart">Null where starting at sign-in is not supported.</param>
    public SettingsViewModel(IServiceClient client, IAutostart? autostart, ClaudeBackupViewModel claudeBackup) : base(client)
    {
        _autostart = autostart;
        ClaudeBackup = claudeBackup;
        VpnExit.Changed += OnEdited;
        client.AdaptersChanged += ReloadAdapters;
    }

    public VpnExitViewModel VpnExit { get; } = new();

    public ClaudeBackupViewModel ClaudeBackup { get; }

    public IReadOnlyList<CheckModeOption> CheckModes => CheckModeOption.All;

    public bool IsAutostartSupported => _autostart is not null;

    /// <summary>Belongs to the app rather than to the service, so it is applied at once.</summary>
    public bool IsAutostartEnabled
    {
        get => _autostart?.IsEnabled ?? false;
        set
        {
            if (_autostart is not null)
            {
                _autostart.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    [ObservableProperty]
    public partial CheckModeOption CheckMode { get; set; } = CheckModeOption.All[0];

    [ObservableProperty]
    public partial decimal? SafeInterval { get; set; }

    [ObservableProperty]
    public partial decimal? UnsafeInterval { get; set; }

    [ObservableProperty]
    public partial string V4Services { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string V6Services { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ProtectedHosts { get; set; } = string.Empty;

    protected override void Load(ZaslonSettings settings)
    {
        VpnExit.IsProxy = settings is { IsConfirmed: true, Adapters.Count: 0 };
        VpnExit.Load(Client.Adapters, settings.Adapters);
        CheckMode = CheckModeOption.Get(settings.CheckMode);
        SafeInterval = settings.SafeIntervalSeconds;
        UnsafeInterval = settings.UnsafeIntervalSeconds;
        V4Services = Lines.Join(settings.V4Services);
        V6Services = Lines.Join(settings.V6Services);
        ProtectedHosts = Lines.Join(settings.ProtectedHosts);
    }

    protected override ZaslonSettings Apply(ZaslonSettings settings) => settings with
    {
        Adapters = VpnExit.Selected,
        CheckMode = CheckMode.Mode,
        SafeIntervalSeconds = (int)(SafeInterval ?? settings.SafeIntervalSeconds),
        UnsafeIntervalSeconds = (int)(UnsafeInterval ?? settings.UnsafeIntervalSeconds),
        V4Services = Lines.Split(V4Services),
        V6Services = Lines.Split(V6Services),
        ProtectedHosts = Lines.Split(ProtectedHosts),
    };

    protected override string? Validate() => VpnExit.IsChosen
        ? SettingsValidation.FindError(Apply(new ZaslonSettings()))
        : VpnExitViewModel.MissingChoice;

    partial void OnCheckModeChanged(CheckModeOption value) => OnEdited();

    partial void OnSafeIntervalChanged(decimal? value) => OnEdited();

    partial void OnUnsafeIntervalChanged(decimal? value) => OnEdited();

    partial void OnV4ServicesChanged(string value) => OnEdited();

    partial void OnV6ServicesChanged(string value) => OnEdited();

    partial void OnProtectedHostsChanged(string value) => OnEdited();

    /// <summary>Keeps the choice, saved or not.</summary>
    private void ReloadAdapters() =>
        VpnExit.Load(Client.Adapters, IsDirty ? VpnExit.Adapters.Selected : Client.Settings?.Adapters ?? []);
}
