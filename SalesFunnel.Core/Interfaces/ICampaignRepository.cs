using SalesFunnel.Core.Entities;

namespace SalesFunnel.Core.Interfaces;

public interface ICampaignRepository
{
    Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Campaign?> GetByIdWithStepsAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Campaign>> GetAllActiveAsync(CancellationToken ct = default);
    Task AddAsync(Campaign campaign, CancellationToken ct = default);
    Task UpdateAsync(Campaign campaign, CancellationToken ct = default);
}
