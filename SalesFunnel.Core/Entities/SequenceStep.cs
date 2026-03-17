using SalesFunnel.Core.Enums;

namespace SalesFunnel.Core.Entities;

public class SequenceStep
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CampaignId { get; set; }
    public Campaign? Campaign { get; set; }

    public int StepOrder { get; set; }              // 1, 2, 3 ...
    public ChannelType Channel { get; set; }
    public int DelayHours { get; set; }             // hours after previous step (or lead creation for step 1)
    public string Subject { get; set; } = string.Empty;   // email subject or SMS label
    public string BodyTemplate { get; set; } = string.Empty;  // supports {{FirstName}}, {{CompanyName}} etc.

    /// <summary>
    /// If true, only send if the lead has NOT responded to any prior step.
    /// </summary>
    public bool OnlyIfNoReply { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
