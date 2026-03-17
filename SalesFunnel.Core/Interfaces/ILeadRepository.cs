using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;

namespace SalesFunnel.Core.Interfaces;

public interface ILeadRepository
{
    Task<Lead?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Lead?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetByStatusAsync(LeadStatus status, CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetDueForFollowUpAsync(DateTime asOf, CancellationToken ct = default);
    Task<IEnumerable<Lead>> GetByCampaignAsync(Guid campaignId, CancellationToken ct = default);
    Task AddAsync(Lead lead, CancellationToken ct = default);
    Task UpdateAsync(Lead lead, CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
    Task<int> GetCountByStatusAsync(LeadStatus status, CancellationToken ct = default);
}
