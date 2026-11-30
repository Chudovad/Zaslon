namespace Zaslon.Domain.Protection;

public sealed record CheckIntervals(TimeSpan WhenSafe, TimeSpan WhenUnsafe)
{
    public static CheckIntervals Default { get; } = new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(2));
}
