using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;
using SalesFunnel.Infrastructure.Data;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Dashboard analytics: pipeline summary, conversion rates, campaign performance.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly ILeadRepository _leads;
    private readonly AppDbContext _db;

    public AnalyticsController(ILeadRepository leads, AppDbContext db)
    {
        _leads = leads;
        _db = db;
    }

    // GET api/analytics/pipeline
    [HttpGet("pipeline")]
    public async Task<IActionResult> Pipeline(CancellationToken ct)
    {
        var statusCounts = await _db.Leads
            .GroupBy(l => l.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var scoreCounts = await _db.Leads
            .GroupBy(l => l.Score)
            .Select(g => new { Score = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var total = await _leads.GetTotalCountAsync(ct);
        var booked = await _leads.GetCountByStatusAsync(LeadStatus.AppointmentBooked, ct);
        var won = await _leads.GetCountByStatusAsync(LeadStatus.Won, ct);

        return Ok(new
        {
            Total = total,
            AppointmentBookingRate = total > 0 ? Math.Round((double)booked / total * 100, 2) : 0,
            WinRate = total > 0 ? Math.Round((double)won / total * 100, 2) : 0,
            ByStatus = statusCounts,
            ByScore = scoreCounts
        });
    }

    // GET api/analytics/campaigns
    [HttpGet("campaigns")]
    public async Task<IActionResult> CampaignPerformance(CancellationToken ct)
    {
        var stats = await _db.Campaigns
            .Where(c => c.IsActive)
            .Select(c => new
            {
                CampaignId   = c.Id,
                CampaignName = c.Name,
                TotalLeads   = c.Leads.Count,
                Booked       = c.Leads.Count(l => l.Status == LeadStatus.AppointmentBooked
                                                || l.Status == LeadStatus.AppointmentCompleted
                                                || l.Status == LeadStatus.Won),
                Won          = c.Leads.Count(l => l.Status == LeadStatus.Won),
                StepCount    = c.SequenceSteps.Count
            })
            .ToListAsync(ct);

        return Ok(stats);
    }

    // GET api/analytics/activity?days=7
    [HttpGet("activity")]
    public async Task<IActionResult> RecentActivity([FromQuery] int days = 7, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddDays(-days);
        var activity = await _db.LeadActivities
            .Where(a => a.OccurredAt >= since)
            .GroupBy(a => a.ActivityType)
            .Select(g => new { ActivityType = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var newLeads = await _db.Leads.CountAsync(l => l.CreatedAt >= since, ct);

        return Ok(new { Since = since, NewLeads = newLeads, ActivityBreakdown = activity });
    }
}
