using SalesFunnel.Core.Enums;

namespace SalesFunnel.Core.Entities;

public class Campaign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Industry TargetIndustry { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<SequenceStep> SequenceSteps { get; set; } = new List<SequenceStep>();
    public ICollection<Lead> Leads { get; set; } = new List<Lead>();
}
