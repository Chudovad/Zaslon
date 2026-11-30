using Kordon.Domain.Processes;
using Kordon.Domain.Programs;
using Kordon.Domain.Settings;
using Kordon.Infrastructure.Storage;

namespace Kordon.Infrastructure.Tests;

public sealed class JsonFileTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("kordon-tests").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string FilePath => Path.Combine(_folder, "file.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Missing_file_gives_nothing() =>
        Assert.Null(await new JsonFile<KordonSettings>(FilePath).LoadAsync(Token));

    [Fact]
    public async Task Settings_survive_a_round_trip()
    {
        var program = new ProtectedProgram("app", "App", [new ProcessMatcher(MatchKind.PathPart, @"\app\")]);
        var settings = new KordonSettings { IsConfirmed = true, CustomPrograms = [program], AllowedCountries = ["DE"] };
        var file = new JsonFile<KordonSettings>(FilePath);

        await file.SaveAsync(settings, Token);

        Assert.Equivalent(settings, await file.LoadAsync(Token), strict: true);
    }

    [Fact]
    public async Task Damaged_file_is_read_from_the_backup()
    {
        var file = new JsonFile<RuntimeState>(FilePath);
        await file.SaveAsync(new RuntimeState { OffBootId = "1" }, Token);
        await file.SaveAsync(new RuntimeState { OffBootId = "2" }, Token);
        await File.WriteAllTextAsync(FilePath, "{", Token);

        Assert.Equal("1", (await file.LoadAsync(Token))?.OffBootId);
    }

    [Fact]
    public async Task Journal_keeps_the_exact_start_time()
    {
        var identity = new ProcessIdentity(10, new DateTimeOffset(638_000_000_000_000_001, TimeSpan.Zero));
        var journal = new JsonFreezeJournal(FilePath);

        await journal.SaveAsync([identity], Token);

        Assert.Equal([identity], await journal.LoadAsync(Token));
    }
}
