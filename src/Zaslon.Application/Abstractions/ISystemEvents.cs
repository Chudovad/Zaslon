namespace Zaslon.Application.Abstractions;

/// <summary>System events that make protection look again before its next step.</summary>
public interface ISystemEvents
{
    /// <summary>Routes, addresses or interfaces have changed.</summary>
    event Action? NetworkChanged;

    /// <summary>The computer is going to sleep; handlers must be quick.</summary>
    event Action? Suspending;

    event Action? Resumed;

    /// <summary>A new version of a protected program may have been installed.</summary>
    event Action? InstalledProgramsChanged;
}
