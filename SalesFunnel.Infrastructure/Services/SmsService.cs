using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SalesFunnel.Core.Interfaces;
using Twilio;
using Twilio.Rest.Api.V2010.Account;

namespace SalesFunnel.Infrastructure.Services;

public class SmsService : ISmsService
{
    private readonly string _fromNumber;
    private readonly ILogger<SmsService> _logger;

    public SmsService(IConfiguration config, ILogger<SmsService> logger)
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

    public async Task<bool> SendAsync(string toPhone, string message, CancellationToken ct = default)
    {
        try
        {
            var msgResource = await MessageResource.CreateAsync(
                body: message,
                from: new Twilio.Types.PhoneNumber(_fromNumber),
                to: new Twilio.Types.PhoneNumber(toPhone));

            _logger.LogInformation("SMS sent to {Phone}: SID={Sid} Status={Status}",
                toPhone, msgResource.Sid, msgResource.Status);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMS to {Phone}", toPhone);
            return false;
        }
    }
}
