using System.Runtime.Versioning;
using System.Security;
using Zaslon.Contracts;

namespace Zaslon.App.Services;

/// <summary>Starts the app in the menu bar when the user signs in, by a launch agent of the user.</summary>
[SupportedOSPlatform("macos")]
internal sealed class MacAutostart : IAutostart
{
    private static readonly string Path = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ZaslonAutostart.LaunchAgentFolder,
        ZaslonAutostart.LaunchAgentFile);

    /// <summary>Enabled only if the agent starts this very copy of the app.</summary>
    public bool IsEnabled
    {
        get => File.Exists(Path) && File.ReadAllText(Path) == CreateAgent();
        set
        {
            if (value)
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
                File.WriteAllText(Path, CreateAgent());
            }
            else
            {
                File.Delete(Path);
            }
        }
    }

    private static string CreateAgent() => $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
        <plist version="1.0">
        <dict>
            <key>Label</key>
            <string>{ZaslonAutostart.LaunchAgentLabel}</string>
            <key>ProgramArguments</key>
            <array>
                <string>{SecurityElement.Escape(Environment.ProcessPath)}</string>
                <string>{AppProfile.HiddenOption}</string>
            </array>
            <key>RunAtLoad</key>
            <true/>
            <key>ProcessType</key>
            <string>Interactive</string>
        </dict>
        </plist>
        """;
}
