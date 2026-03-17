using SalesFunnel.Core.Entities;

namespace SalesFunnel.Core.Interfaces;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Appointment>> GetByLeadIdAsync(Guid leadId, CancellationToken ct = default);
    Task<IEnumerable<Appointment>> GetUpcomingAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task AddAsync(Appointment appointment, CancellationToken ct = default);
    Task UpdateAsync(Appointment appointment, CancellationToken ct = default);
}
