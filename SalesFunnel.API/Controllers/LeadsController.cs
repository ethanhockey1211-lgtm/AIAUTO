using Microsoft.AspNetCore.Mvc;
using SalesFunnel.API.Models.DTOs;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Manage leads: create, update status, trigger AI scoring, enroll in campaigns, handle replies.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class LeadsController : ControllerBase
{
    private readonly ILeadRepository _leads;
    private readonly ISequenceEngine _engine;
    private readonly IAILeadScoringService _aiScoring;
    private readonly ILogger<LeadsController> _logger;

    public LeadsController(
        ILeadRepository leads,
        ISequenceEngine engine,
        IAILeadScoringService aiScoring,
        ILogger<LeadsController> logger)
    {
        _leads = leads;
        _engine = engine;
        _aiScoring = aiScoring;
        _logger = logger;
    }

    // GET api/leads
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var all = await _leads.GetAllAsync(ct);
        return Ok(all);
    }

    // GET api/leads/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var lead = await _leads.GetByIdAsync(id, ct);
        return lead is null ? NotFound() : Ok(lead);
    }

    // GET api/leads/status/{status}
    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(LeadStatus status, CancellationToken ct)
    {
        var result = await _leads.GetByStatusAsync(status, ct);
        return Ok(result);
    }

    // POST api/leads
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateLeadDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Deduplicate by email
        var existing = await _leads.GetByEmailAsync(dto.Email, ct);
        if (existing is not null)
            return Conflict(new { message = "Lead with this email already exists.", id = existing.Id });

        var lead = new Lead
        {
            FirstName   = dto.FirstName,
            LastName    = dto.LastName,
            Email       = dto.Email,
            Phone       = dto.Phone,
            CompanyName = dto.CompanyName,
            Industry    = dto.Industry,
            Source      = dto.Source,
            UtmCampaign = dto.UtmCampaign,
            UtmMedium   = dto.UtmMedium,
            Notes       = dto.Notes
        };

        await _leads.AddAsync(lead, ct);

        // Optionally auto-enroll in campaign
        if (dto.CampaignId.HasValue)
        {
            await _engine.EnrollLeadAsync(lead.Id, dto.CampaignId.Value, ct);
            lead = await _leads.GetByIdAsync(lead.Id, ct) ?? lead;
        }

        return CreatedAtAction(nameof(GetById), new { id = lead.Id }, lead);
    }

    // PATCH api/leads/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateLeadStatusDto dto, CancellationToken ct)
    {
        var lead = await _leads.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();

        lead.Status = dto.Status;
        if (dto.Notes != null) lead.Notes = dto.Notes;
        await _leads.UpdateAsync(lead, ct);
        return Ok(lead);
    }

    // POST api/leads/{id}/enroll/{campaignId}
    [HttpPost("{id:guid}/enroll/{campaignId:guid}")]
    public async Task<IActionResult> Enroll(Guid id, Guid campaignId, CancellationToken ct)
    {
        await _engine.EnrollLeadAsync(id, campaignId, ct);
        var lead = await _leads.GetByIdAsync(id, ct);
        return Ok(lead);
    }

    // POST api/leads/{id}/score
    [HttpPost("{id:guid}/score")]
    public async Task<IActionResult> ScoreWithAI(Guid id, CancellationToken ct)
    {
        var lead = await _leads.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();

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
        await _leads.UpdateAsync(lead, ct);

        return Ok(new
        {
            lead.Id,
            lead.AiScorePoints,
            lead.Score,
            lead.AiScoreRationale,
            result.RecommendedAction
        });
    }

    // POST api/leads/{id}/optout
    [HttpPost("{id:guid}/optout")]
    public async Task<IActionResult> OptOut(Guid id, CancellationToken ct)
    {
        var lead = await _leads.GetByIdAsync(id, ct);
        if (lead is null) return NotFound();
        lead.OptedOut = true;
        lead.NextFollowUpAt = null;
        await _leads.UpdateAsync(lead, ct);
        return Ok(new { message = "Lead opted out." });
    }

    // POST api/leads/webhooks/reply  — called by SendGrid/Twilio inbound webhook
    [HttpPost("webhooks/reply")]
    public async Task<IActionResult> WebhookReply([FromForm] string? leadId, [FromForm] string? text, CancellationToken ct)
    {
        if (!Guid.TryParse(leadId, out var lid))
            return BadRequest("leadId is required.");
        await _engine.HandleLeadReplyAsync(lid, text ?? string.Empty, ct);
        return Ok();
    }
}
