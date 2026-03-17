namespace SalesFunnel.Core.Interfaces;

public interface ISmsService
{
    Task<bool> SendAsync(string toPhone, string message, CancellationToken ct = default);
}
