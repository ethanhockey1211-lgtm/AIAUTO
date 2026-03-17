namespace SalesFunnel.Core.Entities;

public class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LeadId { get; set; }
    public Lead? Lead { get; set; }

    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 30;
    public string? MeetingUrl { get; set; }
    public string? Notes { get; set; }
    public bool IsConfirmed { get; set; } = false;
    public bool IsCancelled { get; set; } = false;
    public bool IsCompleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
