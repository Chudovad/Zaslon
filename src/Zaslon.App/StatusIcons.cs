using Avalonia.Controls;
using Avalonia.Platform;
using Zaslon.App.Texts;

namespace Zaslon.App;

/// <summary>Icons of the tray and of the window by colour.</summary>
internal static class StatusIcons
{
    private static readonly Dictionary<Indicator, WindowIcon> Icons = Enum.GetValues<Indicator>().ToDictionary(x => x, Load);

    public static WindowIcon Get(Indicator indicator) => Icons[indicator];

    private static WindowIcon Load(Indicator indicator)
    {
        var name = indicator.ToString().ToLowerInvariant();
        using var stream = AssetLoader.Open(new Uri($"avares://Zaslon.App/Assets/{name}.ico"));
        return new WindowIcon(stream);
    }
}
