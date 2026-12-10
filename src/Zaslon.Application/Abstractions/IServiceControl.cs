namespace Zaslon.Application.Abstractions;

/// <summary>Controls the installed service from outside of it.</summary>
public interface IServiceControl
{
    /// <summary>Does nothing if the service is not running.</summary>
    void Stop(TimeSpan timeout);
}
