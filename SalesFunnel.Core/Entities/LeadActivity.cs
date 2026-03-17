using SalesFunnel.Core.Enums;

namespace SalesFunnel.Core.Entities;

public class LeadActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LeadId { get; set; }
    public Lead? Lead { get; set; }

    public ChannelType Channel { get; set; }
    public string ActivityType { get; set; } = string.Empty;  // "Sent", "Opened", "Clicked", "Replied", "Booked"
    public string? Details { get; set; }
    public int? SequenceStepOrder { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
