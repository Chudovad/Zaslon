using Kordon.Domain.Programs;

namespace Kordon.App.ViewModels;

internal static class PresetOptions
{
    public static IEnumerable<SelectableViewModel<string>> Create(IReadOnlyList<string> enabled) =>
        ProgramPresets.All.Select(preset => new SelectableViewModel<string>(preset.Id, preset.Name, Describe(preset))
        {
            IsSelected = enabled.Contains(preset.Id),
        });

    private static string Describe(ProtectedProgram preset) =>
        preset == ProgramPresets.Claude ? "Приложение и Claude Code" : string.Empty;
}
