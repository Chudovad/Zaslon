using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Kordon.App.Services;

/// <summary>Starts the app in the tray when the user signs in.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsAutostart(string name) : IAutostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private static string Command => $"\"{Environment.ProcessPath}\" {AppProfile.HiddenOption}";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(name) as string == Command;
        }

        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value)
            {
                key.SetValue(name, Command);
            }
            else
            {
                key.DeleteValue(name, throwOnMissingValue: false);
            }
        }
    }
}
