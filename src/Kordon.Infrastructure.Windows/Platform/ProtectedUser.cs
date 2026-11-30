using System.Security.Principal;
using Microsoft.Win32;

namespace Kordon.Infrastructure.Windows.Platform;

/// <summary>The user whose programs are protected. The service itself runs under another account.</summary>
public sealed record ProtectedUser(SecurityIdentifier Sid)
{
    private const string ProfileList = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\";

    public static ProtectedUser Current()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new ProtectedUser(identity.User!);
    }

    public string? GetLocalAppData()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ProfileList + Sid.Value);
        return key?.GetValue("ProfileImagePath") is string profile ? Path.Combine(profile, "AppData", "Local") : null;
    }

    /// <summary>Null while the user is not signed in.</summary>
    public RegistryKey? OpenRegistry(string path) => Registry.Users.OpenSubKey($@"{Sid.Value}\{path}");
}
