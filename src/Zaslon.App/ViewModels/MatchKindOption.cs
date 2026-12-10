using Zaslon.App.Texts;
using Zaslon.Domain.Programs;

namespace Zaslon.App.ViewModels;

internal sealed record MatchKindOption(MatchKind Kind, string Name, string Hint)
{
    public static IReadOnlyList<MatchKindOption> All { get; } =
    [
        new(MatchKind.ExecutableName, "Имя файла", $"Например, {PlatformTexts.ExecutableExample}"),
        new(MatchKind.PathPart, "Часть пути", $"Например, {PlatformTexts.PathExample}"),
        new(MatchKind.CommandLinePart, "Часть командной строки", PlatformTexts.CommandLineHint),
    ];

    public static MatchKindOption Get(MatchKind kind) => All.First(option => option.Kind == kind);
}
