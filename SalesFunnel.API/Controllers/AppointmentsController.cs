using Microsoft.AspNetCore.Mvc;
using SalesFunnel.API.Models.DTOs;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentRepository _appointments;
    private readonly ILeadRepository _leads;

    public AppointmentsController(IAppointmentRepository appointments, ILeadRepository leads)
    {
        _appointments = appointments;
        _leads = leads;
    }

    // GET api/appointments/upcoming?from=...&to=...
    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
    {
        var start = from ?? DateTime.UtcNow;
        var end   = to   ?? DateTime.UtcNow.AddDays(7);
        return Ok(await _appointments.GetUpcomingAsync(start, end, ct));
    }

    // GET api/appointments/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var appt = await _appointments.GetByIdAsync(id, ct);
        return appt is null ? NotFound() : Ok(appt);
    }

    // POST api/appointments
    [HttpPost]
    public async Task<IActionResult> Book([FromBody] BookAppointmentDto dto, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var lead = await _leads.GetByIdAsync(dto.LeadId, ct);
        if (lead is null) return BadRequest("Lead not found.");

        var appt = new Appointment
        {
            LeadId          = dto.LeadId,
            ScheduledAt     = dto.ScheduledAt.ToUniversalTime(),
            DurationMinutes = dto.DurationMinutes,
            MeetingUrl      = dto.MeetingUrl,
            Notes           = dto.Notes
        };

        await _appointments.AddAsync(appt, ct);

        // Advance lead status
        lead.Status = LeadStatus.AppointmentBooked;
        lead.NextFollowUpAt = null;
        await _leads.UpdateAsync(lead, ct);

        return CreatedAtAction(nameof(GetById), new { id = appt.Id }, appt);
    }

    // PATCH api/appointments/{id}/confirm
    [HttpPatch("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
        => await PatchAppointment(id, a => a.IsConfirmed = true, ct);

    // PATCH api/appointments/{id}/cancel
    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => await PatchAppointment(id, a => a.IsCancelled = true, ct);

    // PATCH api/appointments/{id}/complete
    [HttpPatch("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var appt = await _appointments.GetByIdAsync(id, ct);
        if (appt is null) return NotFound();
        appt.IsCompleted = true;
        await _appointments.UpdateAsync(appt, ct);

        var lead = await _leads.GetByIdAsync(appt.LeadId, ct);
        if (lead is not null)
        {
            lead.Status = LeadStatus.AppointmentCompleted;
            await _leads.UpdateAsync(lead, ct);
        }
        return Ok(appt);
    }

    private async Task<IActionResult> PatchAppointment(Guid id, Action<Appointment> mutate, CancellationToken ct)
    {
        var appt = await _appointments.GetByIdAsync(id, ct);
        if (appt is null) return NotFound();
        mutate(appt);
        await _appointments.UpdateAsync(appt, ct);
        return Ok(appt);
    }
}
