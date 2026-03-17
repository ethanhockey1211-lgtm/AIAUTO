using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;

namespace SalesFunnel.Infrastructure.Repositories;

public class LeadRepository : ILeadRepository
{
    private readonly AppDbContext _db;

    public LeadRepository(AppDbContext db) => _db = db;

    public Task<Lead?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Leads
              .Include(l => l.Activities)
              .Include(l => l.Appointments)
              .FirstOrDefaultAsync(l => l.Id == id, ct);

    public Task<Lead?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _db.Leads.FirstOrDefaultAsync(l => l.Email == email.ToLower(), ct);

    public async Task<IEnumerable<Lead>> GetAllAsync(CancellationToken ct = default)
        => await _db.Leads.OrderByDescending(l => l.CreatedAt).ToListAsync(ct);

    public async Task<IEnumerable<Lead>> GetByStatusAsync(LeadStatus status, CancellationToken ct = default)
        => await _db.Leads.Where(l => l.Status == status).ToListAsync(ct);

    public async Task<IEnumerable<Lead>> GetDueForFollowUpAsync(DateTime asOf, CancellationToken ct = default)
        => await _db.Leads
                    .Where(l => l.NextFollowUpAt != null
                             && l.NextFollowUpAt <= asOf
                             && !l.OptedOut
                             && l.Status != LeadStatus.Won
                             && l.Status != LeadStatus.Lost)
                    .Include(l => l.Campaign)
                    .ToListAsync(ct);

    public async Task<IEnumerable<Lead>> GetByCampaignAsync(Guid campaignId, CancellationToken ct = default)
        => await _db.Leads.Where(l => l.CampaignId == campaignId).ToListAsync(ct);

    public async Task AddAsync(Lead lead, CancellationToken ct = default)
    {
        lead.Email = lead.Email.ToLower();
        await _db.Leads.AddAsync(lead, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Lead lead, CancellationToken ct = default)
    {
        lead.UpdatedAt = DateTime.UtcNow;
        _db.Leads.Update(lead);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> GetTotalCountAsync(CancellationToken ct = default)
        => _db.Leads.CountAsync(ct);

    public Task<int> GetCountByStatusAsync(LeadStatus status, CancellationToken ct = default)
        => _db.Leads.CountAsync(l => l.Status == status, ct);
}
