using System.Runtime.Versioning;
using Microsoft.Win32;
using Zaslon.Contracts;

namespace Zaslon.App.Services;

/// <summary>Starts the app in the tray when the user signs in.</summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsAutostart : IAutostart
{
    private static string Command => $"\"{Environment.ProcessPath}\" {AppProfile.HiddenOption}";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(ZaslonAutostart.RunKey);
            return key?.GetValue(ZaslonAutostart.ValueName) as string == Command;
        }

        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(ZaslonAutostart.RunKey);
            if (value)
            {
                key.SetValue(ZaslonAutostart.ValueName, Command);
            }
            else
            {
                key.DeleteValue(ZaslonAutostart.ValueName, throwOnMissingValue: false);
            }
        }
    }
}
