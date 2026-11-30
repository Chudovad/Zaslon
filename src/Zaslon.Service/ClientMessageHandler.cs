using Zaslon.Application.Protection;
using Zaslon.Contracts;

namespace Zaslon.Service;

/// <summary>Carries out requests of the window on the protection loop.</summary>
internal sealed class ClientMessageHandler(ProtectionLoop loop)
{
    public async Task<CompletedMessage> HandleAsync(ClientMessage message)
    {
        try
        {
            await loop.InvokeAsync((engine, token) => HandleAsync(engine, message, token));
            return new CompletedMessage(null);
        }
        catch (Exception exception)
        {
            return new CompletedMessage(exception.Message);
        }
    }

    private static Task HandleAsync(ProtectionEngine engine, ClientMessage message, CancellationToken token) => message switch
    {
        ActivateMessage => engine.ActivateAsync(token),
        PauseMessage pause => engine.PauseAsync(GetDuration(pause), token),
        TurnOffMessage => engine.TurnOffAsync(token),
        CheckNowMessage => engine.CheckNowAsync(token),
        SaveSettingsMessage save => engine.UpdateSettingsAsync(save.Settings, token),
        _ => throw new NotSupportedException(message.GetType().Name),
    };

    private static TimeSpan? GetDuration(PauseMessage pause) =>
        pause.Minutes is { } minutes ? TimeSpan.FromMinutes(minutes) : null;
}
