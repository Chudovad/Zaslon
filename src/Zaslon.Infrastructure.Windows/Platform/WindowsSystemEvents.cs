using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.Windows.Network;
using Zaslon.Infrastructure.Windows.Programs;

namespace Zaslon.Infrastructure.Windows.Platform;

internal sealed class WindowsSystemEvents : ISystemEvents, IDisposable
{
    private readonly NetworkEvents _network = new();
    private readonly PowerEvents _power = new();
    private readonly InstallFolderWatcher _folders;

    public WindowsSystemEvents(ProtectedUser user)
    {
        _folders = new InstallFolderWatcher(user);
        _network.Changed += () => NetworkChanged?.Invoke();
        _power.Suspending += () => Suspending?.Invoke();
        _power.Resumed += () => Resumed?.Invoke();
        _folders.Changed += () => InstalledProgramsChanged?.Invoke();
    }

    public event Action? NetworkChanged;

    public event Action? Suspending;

    public event Action? Resumed;

    public event Action? InstalledProgramsChanged;

    public void Dispose()
    {
        _folders.Dispose();
        _power.Dispose();
        _network.Dispose();
    }
}
