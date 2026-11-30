using Zaslon.Domain.Network;

namespace Zaslon.App.ViewModels;

internal sealed record CheckModeOption(CheckMode Mode, string Name)
{
    public static IReadOnlyList<CheckModeOption> All { get; } =
    [
        new(CheckMode.Full, "Внешний адрес и адрес, который видят защищаемые сервисы"),
        new(CheckMode.ServicesOnly, "Только адрес, который видят защищаемые сервисы"),
    ];

    public static CheckModeOption Get(CheckMode mode) => All.First(option => option.Mode == mode);
}
