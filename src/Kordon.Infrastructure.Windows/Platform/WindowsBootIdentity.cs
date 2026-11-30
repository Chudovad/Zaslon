using Kordon.Application.Abstractions;
using Microsoft.Win32;

namespace Kordon.Infrastructure.Windows.Platform;

/// <summary>Uses the boot counter that Windows increments on every start.</summary>
public sealed class WindowsBootIdentity : IBootIdentity
{
    private const string Key = @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management\PrefetchParameters";

    public string? GetBootId()
    {
        using var key = Registry.LocalMachine.OpenSubKey(Key);
        return key?.GetValue("BootId")?.ToString();
    }
}
