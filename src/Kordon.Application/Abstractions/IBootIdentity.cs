namespace Kordon.Application.Abstractions;

public interface IBootIdentity
{
    /// <summary>Different after every restart of the system. Null when unknown.</summary>
    string? GetBootId();
}
