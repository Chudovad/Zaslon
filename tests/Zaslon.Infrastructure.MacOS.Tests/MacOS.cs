namespace Zaslon.Infrastructure.MacOS.Tests;

internal static class MacOS
{
    public static void Require() => Assert.SkipUnless(OperatingSystem.IsMacOS(), "Проверяется только на macOS.");
}
