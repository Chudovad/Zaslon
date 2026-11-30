using Kordon.Domain.Programs;

namespace Kordon.App.ViewModels;

internal sealed record MatchKindOption(MatchKind Kind, string Name, string Hint)
{
    public static IReadOnlyList<MatchKindOption> All { get; } =
    [
        new(MatchKind.ExecutableName, "Имя файла", "Например, app.exe"),
        new(MatchKind.PathPart, "Часть пути", @"Например, \Programs\App\"),
        new(MatchKind.CommandLinePart, "Часть командной строки",
            "Только заморозка: фаервол такие программы не ограничивает"),
    ];

    public static MatchKindOption Get(MatchKind kind) => All.First(option => option.Kind == kind);
}
