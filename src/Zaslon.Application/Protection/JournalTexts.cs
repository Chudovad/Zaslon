using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.Application.Protection;

/// <summary>Texts of journal entries.</summary>
internal static class JournalTexts
{
    public const string Sleeping = "Компьютер засыпает: программы заморожены.";
    public const string Awake = "Компьютер проснулся: проверяю сеть.";
    public const string SettingsChanged = "Настройки изменены.";
    public const string PauseEnded = "Пауза закончилась: защита включена.";
    public const string Activated = "Защита включена.";
    public const string TurnedOff = "Защита выключена до следующего запуска приложения или перезагрузки.";
    public const string NetworkChanged = "Сеть изменилась: программы заморожены до проверки.";

    public static string Started(ProtectionMode mode) => mode switch
    {
        ProtectionMode.NotConfigured => "Служба запущена. Защита ещё не настроена.",
        ProtectionMode.Off => "Служба запущена. Защита выключена пользователем.",
        _ => "Служба запущена: программы заморожены до первой проверки.",
    };

    public static string Paused(TimeSpan? duration) => duration is { } value
        ? $"Защита приостановлена на {value.TotalMinutes:0} мин."
        : "Защита приостановлена до перезапуска.";

    public static string FirewallFailed(string error) => $"Не удалось изменить правила фаервола: {error}";

    public static string Verdict(NetworkProblem problem, NetworkObservation observation) =>
        $"{problem.Describe()} IPv4: {Describe(observation.V4)}, IPv6: {Describe(observation.V6)}.";

    public static string Describe(ServiceAnswer answer) =>
        $"{new Uri(answer.Service).Host}: {answer.Address?.ToString() ?? "нет ответа"}{FormatCountry(answer.Country)}";

    private static string Describe(AddressConsensus consensus) =>
        consensus.Address is null ? "нет" : $"{consensus.Address}{FormatCountry(consensus.Country)}";

    private static string FormatCountry(string? country) => country is null ? string.Empty : $" ({country})";
}
