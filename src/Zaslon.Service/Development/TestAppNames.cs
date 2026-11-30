#if DEBUG
namespace Zaslon.Service.Development;

/// <summary>
/// Debug builds see and touch nothing but the test program: freezing Claude, the IDE or the terminal
/// would cut off the development session itself.
/// </summary>
internal static class TestAppNames
{
    private static readonly string[] Names = ["Zaslon.TestApp.exe", "Zaslon.TestChild.exe"];

    public static bool Contains(string executableName) => Names.Contains(executableName, StringComparer.OrdinalIgnoreCase);
}
#endif
