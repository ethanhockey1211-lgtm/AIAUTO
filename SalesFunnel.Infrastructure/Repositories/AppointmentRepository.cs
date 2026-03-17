using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;

namespace SalesFunnel.Infrastructure.Repositories;

public class AppointmentRepository : IAppointmentRepository
{
    private readonly AppDbContext _db;

    public AppointmentRepository(AppDbContext db) => _db = db;

    public Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Appointments.Include(a => a.Lead).FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IEnumerable<Appointment>> GetByLeadIdAsync(Guid leadId, CancellationToken ct = default)
        => await _db.Appointments.Where(a => a.LeadId == leadId).ToListAsync(ct);

    public async Task<IEnumerable<Appointment>> GetUpcomingAsync(DateTime from, DateTime to, CancellationToken ct = default)
        => await _db.Appointments
                    .Include(a => a.Lead)
                    .Where(a => a.ScheduledAt >= from
                             && a.ScheduledAt <= to
                             && !a.IsCancelled)
                    .OrderBy(a => a.ScheduledAt)
                    .ToListAsync(ct);

    public async Task AddAsync(Appointment appointment, CancellationToken ct = default)
    {
        await _db.Appointments.AddAsync(appointment, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Appointment appointment, CancellationToken ct = default)
    {
        _db.Appointments.Update(appointment);
        await _db.SaveChangesAsync(ct);
    }
}
