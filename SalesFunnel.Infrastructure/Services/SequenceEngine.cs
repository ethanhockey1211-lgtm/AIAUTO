using Microsoft.Extensions.Logging;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.Infrastructure.Services;

/// <summary>
/// Core automation engine: enrolls leads into campaign sequences, delivers
/// messages via Email/SMS, and advances or pauses the sequence based on lead behaviour.
/// </summary>
public class SequenceEngine : ISequenceEngine
{
    private readonly ILeadRepository _leads;
    private readonly ICampaignRepository _campaigns;
    private readonly ILeadActivityRepository _activities;
    private readonly IEmailService _email;
    private readonly ISmsService _sms;
    private readonly IAILeadScoringService _aiScoring;
    private readonly ILogger<SequenceEngine> _logger;

    public SequenceEngine(
        ILeadRepository leads,
        ICampaignRepository campaigns,
        ILeadActivityRepository activities,
        IEmailService email,
        ISmsService sms,
        IAILeadScoringService aiScoring,
        ILogger<SequenceEngine> logger)
    {
        _leads = leads;
        _campaigns = campaigns;
        _activities = activities;
        _email = email;
        _sms = sms;
        _aiScoring = aiScoring;
        _logger = logger;
    }

    // -------------------------------------------------------------------------
    // Enroll
    // -------------------------------------------------------------------------

    public async Task EnrollLeadAsync(Guid leadId, Guid campaignId, CancellationToken ct = default)
    {
        var lead = await _leads.GetByIdAsync(leadId, ct)
            ?? throw new InvalidOperationException($"Lead {leadId} not found.");

        var campaign = await _campaigns.GetByIdWithStepsAsync(campaignId, ct)
            ?? throw new InvalidOperationException($"Campaign {campaignId} not found.");

        if (!campaign.SequenceSteps.Any())
        {
            _logger.LogWarning("Campaign {CampaignId} has no sequence steps.", campaignId);
            return;
        }

        lead.CampaignId = campaignId;
        lead.CurrentSequenceStep = 0;  // will be set to 1 by ExecuteStep

        // AI score on enrolment
        await RefreshAiScoreAsync(lead, ct);

        // Send step 1 immediately
        var firstStep = campaign.SequenceSteps.OrderBy(s => s.StepOrder).First();
        await ExecuteStepAsync(lead, firstStep, ct);

        await _leads.UpdateAsync(lead, ct);
        _logger.LogInformation("Lead {LeadId} enrolled into campaign {CampaignId}.", leadId, campaignId);
    }

    // -------------------------------------------------------------------------
    // Process due follow-ups (called by Hangfire every 15 min)
    // -------------------------------------------------------------------------

    public async Task ProcessDueFollowUpsAsync(CancellationToken ct = default)
    {
        var dueleads = await _leads.GetDueForFollowUpAsync(DateTime.UtcNow, ct);
        var count = 0;

        foreach (var lead in dueleads)
        {
            if (lead.OptedOut || lead.CampaignId == null) continue;

            // Check if lead has replied — pause automation if so
            if (await _activities.HasRepliedAsync(lead.Id, ct))
            {
                lead.NextFollowUpAt = null;
                lead.Status = LeadStatus.Contacted;
                await _leads.UpdateAsync(lead, ct);
                continue;
            }

            var campaign = await _campaigns.GetByIdWithStepsAsync(lead.CampaignId.Value, ct);
            if (campaign == null) continue;

            var nextStepOrder = lead.CurrentSequenceStep + 1;
            var nextStep = campaign.SequenceSteps
                .OrderBy(s => s.StepOrder)
                .FirstOrDefault(s => s.StepOrder == nextStepOrder);

            if (nextStep == null)
            {
                // No more steps — mark unresponsive
                lead.NextFollowUpAt = null;
                if (lead.Status == LeadStatus.New || lead.Status == LeadStatus.Contacted)
                    lead.Status = LeadStatus.Unresponsive;
                await _leads.UpdateAsync(lead, ct);
                _logger.LogInformation("Lead {LeadId} has completed all sequence steps.", lead.Id);
                continue;
            }

            await ExecuteStepAsync(lead, nextStep, ct);
            await _leads.UpdateAsync(lead, ct);
            count++;
        }

        _logger.LogInformation("ProcessDueFollowUps: processed {Count} leads.", count);
    }

    // -------------------------------------------------------------------------
    // Handle reply (called by webhook controller)
    // -------------------------------------------------------------------------

    public async Task HandleLeadReplyAsync(Guid leadId, string replyText, CancellationToken ct = default)
    {
        var lead = await _leads.GetByIdAsync(leadId, ct);
        if (lead == null) return;

        await _activities.AddAsync(new LeadActivity
        {
            LeadId = leadId,
            Channel = ChannelType.Email,
            ActivityType = "Replied",
            Details = replyText.Length > 500 ? replyText[..500] : replyText
        }, ct);

        lead.Status = LeadStatus.Contacted;
        lead.NextFollowUpAt = null;  // pause automation
        await _leads.UpdateAsync(lead, ct);

        _logger.LogInformation("Lead {LeadId} replied. Automation paused.", leadId);
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    private async Task ExecuteStepAsync(Lead lead, SequenceStep step, CancellationToken ct)
    {
        var variables = BuildVariables(lead);
        bool sent;

        switch (step.Channel)
        {
            case ChannelType.Email:
                sent = await _email.SendTemplatedAsync(
                    lead.Email, lead.FullName, step.Subject, step.BodyTemplate, variables, ct);
                break;

            case ChannelType.Sms:
                var smsBody = step.BodyTemplate;
                foreach (var kv in variables)
                    smsBody = smsBody.Replace($"{{{{{kv.Key}}}}}", kv.Value);
                sent = await _sms.SendAsync(lead.Phone, smsBody, ct);
                break;

            default:
                _logger.LogWarning("Channel {Channel} not yet implemented.", step.Channel);
                sent = false;
                break;
        }

        if (sent)
        {
            await _activities.AddAsync(new LeadActivity
            {
                LeadId = lead.Id,
                Channel = step.Channel,
                ActivityType = "Sent",
                SequenceStepOrder = step.StepOrder,
                Details = $"Step {step.StepOrder}: {step.Subject}"
            }, ct);

            lead.CurrentSequenceStep = step.StepOrder;
            lead.NextFollowUpAt = DateTime.UtcNow.AddHours(step.DelayHours);
            if (lead.Status == LeadStatus.New)
                lead.Status = LeadStatus.Contacted;
        }
    }

    private async Task RefreshAiScoreAsync(Lead lead, CancellationToken ct)
    {
        try
        {
            var result = await _aiScoring.ScoreLeadAsync(lead, ct);
            lead.AiScorePoints = result.Score;
            lead.AiScoreRationale = result.Rationale;
            lead.AiScoredAt = DateTime.UtcNow;
            lead.Score = result.Score switch
            {
                >= 75 => LeadScore.Urgent,
                >= 50 => LeadScore.Hot,
                >= 25 => LeadScore.Warm,
                _     => LeadScore.Cold
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI scoring failed for lead {LeadId}. Continuing without score.", lead.Id);
        }
    }

    private static Dictionary<string, string> BuildVariables(Lead lead) => new()
    {
        ["FirstName"]   = lead.FirstName,
        ["LastName"]    = lead.LastName,
        ["FullName"]    = lead.FullName,
        ["Email"]       = lead.Email,
        ["Phone"]       = lead.Phone,
        ["CompanyName"] = lead.CompanyName ?? "your company",
        ["Industry"]    = lead.Industry.ToString()
    };
}
