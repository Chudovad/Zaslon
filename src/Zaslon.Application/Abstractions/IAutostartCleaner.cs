namespace Zaslon.Application.Abstractions;

/// <summary>Removes the window from autostart of every user before Zaslon is removed.</summary>
public interface IAutostartCleaner
{
    /// <summary>Returns why it failed for some users; an empty list when everything is removed.</summary>
    IReadOnlyList<string> RemoveAll();
}
