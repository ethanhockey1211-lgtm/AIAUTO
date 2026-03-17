using Microsoft.AspNetCore.Mvc;
using SalesFunnel.API.Models.DTOs;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Manage campaigns and their sequence steps.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CampaignsController : ControllerBase
{
    private readonly ICampaignRepository _campaigns;

    public CampaignsController(ICampaignRepository campaigns) => _campaigns = campaigns;

    // GET api/campaigns
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _campaigns.GetAllActiveAsync(ct));

    // GET api/campaigns/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var c = await _campaigns.GetByIdWithStepsAsync(id, ct);
        return c is null ? NotFound() : Ok(c);
    }

    // POST api/campaigns
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCampaignDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var campaign = new Campaign
        {
            Name            = dto.Name,
            Description     = dto.Description,
            TargetIndustry  = dto.TargetIndustry,
            SequenceSteps   = dto.Steps.Select(s => new SequenceStep
            {
                StepOrder    = s.StepOrder,
                Channel      = s.Channel,
                DelayHours   = s.DelayHours,
                Subject      = s.Subject,
                BodyTemplate = s.BodyTemplate,
                OnlyIfNoReply = s.OnlyIfNoReply
            }).ToList()
        };

        await _campaigns.AddAsync(campaign, ct);
        return CreatedAtAction(nameof(GetById), new { id = campaign.Id }, campaign);
    }

    // PATCH api/campaigns/{id}/deactivate
    [HttpPatch("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var c = await _campaigns.GetByIdAsync(id, ct);
        if (c is null) return NotFound();
        c.IsActive = false;
        await _campaigns.UpdateAsync(c, ct);
        return Ok(new { message = "Campaign deactivated." });
    }
}
