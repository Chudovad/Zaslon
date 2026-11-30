namespace Zaslon.Domain.Settings;

/// <summary>What the service must remember between runs besides settings.</summary>
public sealed record RuntimeState
{
    /// <summary>The Windows session (boot) in which the user turned protection off.</summary>
    public string? OffBootId { get; init; }

    /// <summary>Executables already restricted by the firewall.</summary>
    public IReadOnlyList<string> KnownExecutables { get; init; } = [];
}
