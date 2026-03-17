namespace SalesFunnel.Core.Interfaces;

public interface IVoiceCallService
{
    /// <summary>
    /// Initiates an outbound Twilio call to <paramref name="toPhone"/>.
    /// When the call is answered, Twilio fetches TwiML from <paramref name="twimlUrl"/>.
    /// </summary>
    Task<bool> InitiateCallAsync(string toPhone, string twimlUrl, CancellationToken ct = default);
}
