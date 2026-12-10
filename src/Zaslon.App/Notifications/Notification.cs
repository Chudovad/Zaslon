using Zaslon.App.Texts;

namespace Zaslon.App.Notifications;

internal sealed record Notification(Indicator Indicator, string Title, string Text);
