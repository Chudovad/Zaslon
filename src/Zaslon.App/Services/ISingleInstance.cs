namespace Zaslon.App.Services;

/// <summary>Held by the only running copy of the app; a second copy asks it to show its window.</summary>
internal interface ISingleInstance : IDisposable
{
    Task ListenAsync(Action show, CancellationToken cancellationToken);
}
