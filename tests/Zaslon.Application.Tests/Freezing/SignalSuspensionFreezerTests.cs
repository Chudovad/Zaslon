namespace Zaslon.Application.Tests.Freezing;

/// <summary>Suspensions do not add up, as with SIGSTOP and SIGCONT on macOS.</summary>
public sealed class SignalSuspensionFreezerTests() : ProcessFreezerTests(suspensionsAddUp: false);
