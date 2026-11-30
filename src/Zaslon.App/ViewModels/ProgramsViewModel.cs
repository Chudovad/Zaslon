using Zaslon.App.Services;
using Zaslon.Domain.Settings;

namespace Zaslon.App.ViewModels;

internal sealed class ProgramsViewModel : SettingsPageViewModel
{
    public ProgramsViewModel(IServiceClient client) : base(client)
    {
        Presets.Changed += OnEdited;
        Custom.Changed += OnEdited;
        NeverFreeze.Changed += OnEdited;
    }

    public SelectionViewModel<string> Presets { get; } = new();

    public CustomProgramsViewModel Custom { get; } = new();

    public TextListViewModel NeverFreeze { get; } = TextLists.CreateExecutables();

    protected override void Load(ZaslonSettings settings)
    {
        Presets.Load(PresetOptions.Create(settings.EnabledPresets));
        Custom.Load(settings.CustomPrograms);
        NeverFreeze.Load(settings.NeverFreeze);
    }

    protected override ZaslonSettings Apply(ZaslonSettings settings) => settings with
    {
        EnabledPresets = Presets.Selected,
        CustomPrograms = Custom.Programs,
        NeverFreeze = NeverFreeze.Values,
    };
}
