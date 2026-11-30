using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zaslon.App.Services;
using Zaslon.Contracts;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

/// <summary>A section that edits a part of settings and saves it on demand.</summary>
internal abstract partial class SettingsPageViewModel : ObservableObject
{
    private bool _isLoading;

    protected SettingsPageViewModel(IServiceClient client)
    {
        Client = client;
        client.SettingsChanged += OnSettingsChanged;
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(RevertCommand))]
    public partial bool IsDirty { get; private set; }

    [ObservableProperty]
    public partial string? Error { get; private set; }

    protected IServiceClient Client { get; }

    /// <summary>Fills the fields.</summary>
    protected abstract void Load(ZaslonSettings settings);

    /// <summary>Returns settings with the fields of this section.</summary>
    protected abstract ZaslonSettings Apply(ZaslonSettings settings);

    /// <summary>Returns a text that explains why the fields cannot be saved.</summary>
    protected virtual string? Validate() => null;

    protected void OnEdited()
    {
        if (_isLoading || Client.Settings is not { } settings)
        {
            return;
        }

        Error = null;
        IsDirty = !AreEqual(settings, Apply(settings));
    }

    /// <summary>Lists inside settings have no value equality, so stored forms are compared.</summary>
    private static bool AreEqual(ZaslonSettings first, ZaslonSettings second) =>
        MessageStream.Serialize(first).AsSpan().SequenceEqual(MessageStream.Serialize(second));

    private void OnSettingsChanged()
    {
        if (!IsDirty || SaveCommand.IsRunning)
        {
            Revert();
        }
    }

    [RelayCommand(CanExecute = nameof(IsDirty))]
    private async Task SaveAsync()
    {
        Error = Validate();
        if (Error is not null || Client.Settings is not { } settings)
        {
            return;
        }

        Error = await Client.SendAsync(new SaveSettingsMessage(Apply(settings)));
        if (Error is null)
        {
            IsDirty = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsDirty))]
    private void Revert()
    {
        if (Client.Settings is not { } settings)
        {
            return;
        }

        _isLoading = true;
        Load(settings);
        _isLoading = false;
        Error = null;
        IsDirty = false;
    }
}
