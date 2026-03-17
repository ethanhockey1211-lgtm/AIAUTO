using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;

namespace SalesFunnel.Infrastructure.Repositories;

public class LeadActivityRepository : ILeadActivityRepository
{
    private readonly AppDbContext _db;

    public LeadActivityRepository(AppDbContext db) => _db = db;

    public async Task<IEnumerable<LeadActivity>> GetByLeadIdAsync(Guid leadId, CancellationToken ct = default)
        => await _db.LeadActivities
                    .Where(a => a.LeadId == leadId)
                    .OrderByDescending(a => a.OccurredAt)
                    .ToListAsync(ct);

    public async Task AddAsync(LeadActivity activity, CancellationToken ct = default)
    {
        await _db.LeadActivities.AddAsync(activity, ct);
        await _db.SaveChangesAsync(ct);
    }

    public Task<bool> HasRepliedAsync(Guid leadId, CancellationToken ct = default)
        => _db.LeadActivities.AnyAsync(
               a => a.LeadId == leadId && a.ActivityType == "Replied", ct);
}
