#if DEBUG
namespace Zaslon.Service.Development;

/// <summary>
/// Debug builds see and touch nothing but the test program: freezing Claude, the IDE or the terminal
/// would cut off the development session itself.
/// </summary>
internal static class TestAppNames
{
    private const string WindowsExtension = ".exe";

    private static readonly string[] Names = ["Zaslon.TestApp", "Zaslon.TestChild"];

    /// <summary>The name has ".exe" on Windows and none on macOS.</summary>
    public static bool Contains(string executableName)
    {
        var name = executableName.EndsWith(WindowsExtension, StringComparison.OrdinalIgnoreCase)
            ? executableName[..^WindowsExtension.Length]
            : executableName;
        return Names.Contains(name, StringComparer.OrdinalIgnoreCase);
    }
}
#endif
