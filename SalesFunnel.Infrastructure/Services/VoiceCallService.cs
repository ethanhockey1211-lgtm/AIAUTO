using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesFunnel.Core.Interfaces;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace SalesFunnel.Infrastructure.Services;

public class VoiceCallService : IVoiceCallService
{
    private readonly string _fromNumber;
    private readonly ILogger<VoiceCallService> _logger;

    public VoiceCallService(IConfiguration config, ILogger<VoiceCallService> logger)
    {
        var accountSid = config["Twilio:AccountSid"]
            ?? throw new InvalidOperationException("Twilio:AccountSid is not configured.");
        var authToken = config["Twilio:AuthToken"]
            ?? throw new InvalidOperationException("Twilio:AuthToken is not configured.");
        _fromNumber = config["Twilio:FromNumber"]
            ?? throw new InvalidOperationException("Twilio:FromNumber is not configured.");
        _logger = logger;

        TwilioClient.Init(accountSid, authToken);
    }

    public async Task<bool> InitiateCallAsync(string toPhone, string twimlUrl, CancellationToken ct = default)
    {
        try
        {
            var call = await CallResource.CreateAsync(
                to: new PhoneNumber(toPhone),
                from: new PhoneNumber(_fromNumber),
                url: new Uri(twimlUrl),
                record: false);

            _logger.LogInformation("Voice call initiated to {Phone}: SID={Sid} Status={Status}",
                toPhone, call.Sid, call.Status);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initiate voice call to {Phone}", toPhone);
            return false;
        }
    }
}
