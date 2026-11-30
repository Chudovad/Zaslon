using Kordon.Domain.Processes;

namespace Kordon.Lab;

/// <summary>
/// The only way Lab selects targets: processes started from the given Kordon.TestApp.exe and their descendants.
/// </summary>
internal sealed class TestAppLocator
{
    private const string ExecutableName = "Kordon.TestApp.exe";

    private static readonly string[] AllowedNames = [ExecutableName, "Kordon.TestChild.exe", "conhost.exe"];

    public TestAppLocator(string executablePath)
    {
        ExecutablePath = Path.GetFullPath(executablePath);
        if (!Path.GetFileName(ExecutablePath).Equals(ExecutableName, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(ExecutablePath))
        {
            throw new ArgumentException($"Lab works only with an existing {ExecutableName}: {ExecutablePath}");
        }
    }

    public string ExecutablePath { get; }

    public IReadOnlyList<ProcessInfo> Find(IReadOnlyList<ProcessInfo> processes)
    {
        var targets = new ProcessTree(processes).CollectWithDescendants(IsTestApp, _ => false);
        var unexpected = targets.FirstOrDefault(target => !IsAllowed(target));
        return unexpected is null
            ? targets
            : throw new InvalidOperationException($"Unexpected process in the TestApp tree: {unexpected}");
    }

    private bool IsTestApp(ProcessInfo process) =>
        string.Equals(process.Path, ExecutablePath, StringComparison.OrdinalIgnoreCase);

    private static bool IsAllowed(ProcessInfo process) =>
        AllowedNames.Contains(process.Name, StringComparer.OrdinalIgnoreCase);
}
