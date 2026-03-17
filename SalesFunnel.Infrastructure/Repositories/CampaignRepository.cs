using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;

namespace SalesFunnel.Infrastructure.Repositories;

public class CampaignRepository : ICampaignRepository
{
    private readonly AppDbContext _db;

    public CampaignRepository(AppDbContext db) => _db = db;

    public Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Campaigns.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Campaign?> GetByIdWithStepsAsync(Guid id, CancellationToken ct = default)
        => _db.Campaigns
              .Include(c => c.SequenceSteps.OrderBy(s => s.StepOrder))
              .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IEnumerable<Campaign>> GetAllActiveAsync(CancellationToken ct = default)
        => await _db.Campaigns
                    .Include(c => c.SequenceSteps.OrderBy(s => s.StepOrder))
                    .Where(c => c.IsActive)
                    .ToListAsync(ct);

    public async Task AddAsync(Campaign campaign, CancellationToken ct = default)
    {
        await _db.Campaigns.AddAsync(campaign, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Campaign campaign, CancellationToken ct = default)
    {
        campaign.UpdatedAt = DateTime.UtcNow;
        _db.Campaigns.Update(campaign);
        await _db.SaveChangesAsync(ct);
    }
}
