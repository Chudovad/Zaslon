using Zaslon.App.Texts;
using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;

namespace Zaslon.App.Notifications;

/// <summary>Chooses which changes are worth telling about. Short rechecks are not.</summary>
internal sealed class NotificationPolicy(TimeProvider timeProvider)
{
    private ProtectionStatus? _previous;
    private NetworkProblem _announced;

    public Notification? Update(ProtectionStatus? status)
    {
        var previous = _previous;
        _previous = status;
        if (status is null)
        {
            return previous is null ? null : ToNotification(null);
        }

        if (status.Mode != ProtectionMode.Active)
        {
            _announced = NetworkProblem.None;
            return null;
        }

        return AnnounceProblem(status)
            ?? AnnounceFirewallError(previous, status)
            ?? AnnouncePauseEnd(previous, status);
    }

    private static Notification ToNotification(ProtectionStatus? status)
    {
        var summary = StatusTexts.Summarize(status);
        return new Notification(summary.Indicator, summary.Title, summary.Details);
    }

    private Notification? AnnounceProblem(ProtectionStatus status)
    {
        var isDecided = status.State == ProtectionState.Safe || status.Reason == FreezeReason.NetworkProblem;
        if (!isDecided || status.Problem == _announced)
        {
            return null;
        }

        _announced = status.Problem;
        return status.Problem == NetworkProblem.None
            ? new Notification(Indicator.Safe, "Сеть снова разрешена", "Программы продолжают работу.")
            : ToNotification(status);
    }

    private static Notification? AnnounceFirewallError(ProtectionStatus? previous, ProtectionStatus status) =>
        status.FirewallError is { } error && error != previous?.FirewallError
            ? new Notification(Indicator.Attention, "Правила фаервола не применены", error)
            : null;

    private Notification? AnnouncePauseEnd(ProtectionStatus? previous, ProtectionStatus status) =>
        previous?.Mode == ProtectionMode.Paused && previous.PausedUntil <= timeProvider.GetUtcNow()
            ? new Notification(Indicator.Safe, "Пауза закончилась", "Защита снова включена.")
            : null;
}
