using SalesFunnel.Core.Enums;

namespace SalesFunnel.Core.Entities;

public class Lead
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public Industry Industry { get; set; }
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public LeadScore Score { get; set; } = LeadScore.Cold;

    // AI scoring fields
    public int AiScorePoints { get; set; }
    public string? AiScoreRationale { get; set; }
    public DateTime? AiScoredAt { get; set; }

    // Source tracking
    public string? Source { get; set; }         // e.g. "Facebook Ad", "Website Form"
    public string? UtmCampaign { get; set; }
    public string? UtmMedium { get; set; }
    public string? Notes { get; set; }

    // Funnel position
    public Guid? CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public int CurrentSequenceStep { get; set; } = 0;
    public DateTime? NextFollowUpAt { get; set; }
    public bool OptedOut { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<LeadActivity> Activities { get; set; } = new List<LeadActivity>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public string FullName => $"{FirstName} {LastName}".Trim();
}
