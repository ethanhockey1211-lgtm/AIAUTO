namespace SalesFunnel.Core.Interfaces;

public interface IEmailService
{
    Task<bool> SendAsync(string toEmail, string toName, string subject, string htmlBody, CancellationToken ct = default);
    Task<bool> SendTemplatedAsync(string toEmail, string toName, string subject, string bodyTemplate,
        Dictionary<string, string> variables, CancellationToken ct = default);
}
