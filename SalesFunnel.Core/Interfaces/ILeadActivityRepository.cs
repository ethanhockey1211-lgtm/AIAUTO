using SalesFunnel.Core.Entities;

namespace SalesFunnel.Core.Interfaces;

public interface ILeadActivityRepository
{
    Task<IEnumerable<LeadActivity>> GetByLeadIdAsync(Guid leadId, CancellationToken ct = default);
    Task AddAsync(LeadActivity activity, CancellationToken ct = default);
    Task<bool> HasRepliedAsync(Guid leadId, CancellationToken ct = default);
}
