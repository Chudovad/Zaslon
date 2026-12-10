using System.ComponentModel;
using Zaslon.Application.Abstractions;
using Zaslon.Infrastructure.MacOS.Native;

namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>Uses the identifier the kernel creates on every start.</summary>
public sealed class MacBootIdentity : IBootIdentity
{
    public string? GetBootId()
    {
        try
        {
            return Sysctl.ReadString("kern.bootsessionuuid");
        }
        catch (Win32Exception)
        {
            return null;
        }
    }
}
