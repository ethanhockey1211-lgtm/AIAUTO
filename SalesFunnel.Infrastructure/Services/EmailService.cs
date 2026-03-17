using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly ISendGridClient _client;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        var apiKey = config["SendGrid:ApiKey"]
            ?? throw new InvalidOperationException("SendGrid:ApiKey is not configured.");
        _fromEmail = config["SendGrid:FromEmail"] ?? "noreply@youragency.com";
        _fromName  = config["SendGrid:FromName"]  ?? "Your Agency";
        _client = new SendGridClient(apiKey);
        _logger = logger;
    }

    public async Task<bool> SendAsync(string toEmail, string toName, string subject, string htmlBody,
        CancellationToken ct = default)
    {
        var msg = MailHelper.CreateSingleEmail(
            new EmailAddress(_fromEmail, _fromName),
            new EmailAddress(toEmail, toName),
            subject, null, htmlBody);

        var response = await _client.SendEmailAsync(msg, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Body.ReadAsStringAsync(ct);
            _logger.LogError("SendGrid failed for {Email}: {Status} - {Body}", toEmail, response.StatusCode, body);
        }
        return response.IsSuccessStatusCode;
    }

    public Task<bool> SendTemplatedAsync(string toEmail, string toName, string subject, string bodyTemplate,
        Dictionary<string, string> variables, CancellationToken ct = default)
    {
        var html = variables.Aggregate(bodyTemplate,
            (current, kv) => current.Replace($"{{{{{kv.Key}}}}}", kv.Value));
        return SendAsync(toEmail, toName, subject, html, ct);
    }
}
