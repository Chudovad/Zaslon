using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.App.Texts;

internal static class StatusTexts
{
    /// <param name="status">Null when the service does not answer.</param>
    public static StatusSummary Summarize(ProtectionStatus? status) => status?.Mode switch
    {
        null => new(Indicator.Attention, "Служба не отвечает",
            "Замороженные программы и правила фаервола остаются, пока служба Zaslon не запустится."),
        ProtectionMode.NotConfigured => new(Indicator.Attention, "Защита не настроена",
            "Программы работают без защиты, пока настройка не подтверждена."),
        ProtectionMode.Paused => new(Indicator.Attention, DescribePause(status), "Программы работают без защиты."),
        ProtectionMode.Off => new(Indicator.Attention, "Защита выключена", "Программы работают без защиты."),
        _ => SummarizeActive(status),
    };

    public static string FormatAddress(string? address, string? country) =>
        (address, country) switch
        {
            (null, _) => "не определён",
            (_, null) => address,
            _ => $"{address} — {CountryNames.Describe(country)}",
        };

    private static StatusSummary SummarizeActive(ProtectionStatus status) => status.State switch
    {
        ProtectionState.Starting => new(Indicator.Attention, "Запуск", "Программы заморожены до первой проверки сети."),
        ProtectionState.Frozen => new(Indicator.Frozen, "Программы заморожены", DescribeReason(status)),
        _ when status.FirewallError is not null => new(Indicator.Attention, "Правила фаервола не применены",
            "Сеть разрешена, но при обрыве VPN программы могут успеть выйти в сеть напрямую."),
        _ => new(Indicator.Safe, "Всё в порядке", "Сеть разрешена, программы работают."),
    };

    private static string DescribeReason(ProtectionStatus status) => status.Reason switch
    {
        FreezeReason.Checking => "Сеть изменилась, идёт проверка.",
        FreezeReason.Sleeping => "Компьютер засыпает.",
        _ => status.Problem.Describe(),
    };

    private static string DescribePause(ProtectionStatus status) => status.PausedUntil is { } until
        ? $"Пауза до {until.ToLocalTime():HH:mm}"
        : "Пауза до перезапуска";
}
