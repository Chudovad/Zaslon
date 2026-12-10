namespace Zaslon.Application.Tests.Freezing;

/// <summary>Suspensions add up, as with NtSuspendProcess on Windows.</summary>
public sealed class CountedSuspensionFreezerTests() : ProcessFreezerTests(suspensionsAddUp: true);
