using Kordon.App.Services;
using Kordon.Domain.Settings;

namespace Kordon.App.ViewModels;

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

    protected override void Load(KordonSettings settings)
    {
        Presets.Load(PresetOptions.Create(settings.EnabledPresets));
        Custom.Load(settings.CustomPrograms);
        NeverFreeze.Load(settings.NeverFreeze);
    }

    protected override KordonSettings Apply(KordonSettings settings) => settings with
    {
        EnabledPresets = Presets.Selected,
        CustomPrograms = Custom.Programs,
        NeverFreeze = NeverFreeze.Values,
    };
}
