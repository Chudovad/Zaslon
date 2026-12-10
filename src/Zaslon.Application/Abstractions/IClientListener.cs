namespace Zaslon.Application.Abstractions;

/// <summary>Accepts connections of windows; only the protected user and administrators may connect.</summary>
public interface IClientListener
{
    Task<Stream> AcceptAsync(CancellationToken cancellationToken);
}
