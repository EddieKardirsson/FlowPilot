namespace FlowPilot.Core.Interfaces;

/// <summary>
/// Abstraherar Gmail API-utskick.
/// Mejl skickas ALDRIG automatiskt – detta interface anropas
/// enbart efter explicit "skicka"-handling av säljaren.
/// </summary>
public interface IEmailClient
{
    Task SendAsync(
        string fromAddress,
        string toAddress,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}
