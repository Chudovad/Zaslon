namespace Kordon.Contracts;

/// <summary>The answer to every client message, in their order.</summary>
/// <param name="Error">Null when the request has been carried out.</param>
public sealed record CompletedMessage(string? Error) : ServerMessage;
