namespace Kordon.App.Texts;

/// <param name="Minutes">Null pauses until restart.</param>
internal sealed record PauseOption(string Name, int? Minutes)
{
    public static IReadOnlyList<PauseOption> All { get; } =
    [
        new("15 минут", 15),
        new("1 час", 60),
        new("до перезапуска", null),
    ];
}
