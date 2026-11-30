namespace Zaslon.Contracts;

/// <param name="Minutes">Null pauses until restart.</param>
public sealed record PauseMessage(int? Minutes) : ClientMessage;
