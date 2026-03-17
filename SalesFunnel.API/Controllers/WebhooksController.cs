using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SalesFunnel.Core.Entities;
using SalesFunnel.Core.Enums;
using SalesFunnel.Core.Interfaces;

namespace SalesFunnel.API.Controllers;

/// <summary>
/// Receives booking webhooks from Cal.com and Calendly.
/// When a booking is created, matches the attendee email to a lead and
/// creates (or cancels) an Appointment record.
/// </summary>
[ApiController]
[Route("api/webhooks")]
public class WebhooksController : ControllerBase
{
    private readonly ILeadRepository _leads;
    private readonly IAppointmentRepository _appointments;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        ILeadRepository leads,
        IAppointmentRepository appointments,
        IConfiguration config,
        ILogger<WebhooksController> logger)
    {
        _leads = leads;
        _appointments = appointments;
        _config = config;
        _logger = logger;
    }

    // ─── Cal.com ──────────────────────────────────────────────────────────────

    // POST api/webhooks/calcom
    [HttpPost("calcom")]
    public async Task<IActionResult> CalCom(CancellationToken ct)
    {
        var body = await ReadBodyAsync();

        // Verify HMAC-SHA256 signature
        var secret = _config["Webhooks:CalComSecret"];
        if (!string.IsNullOrEmpty(secret))
        {
            var sig = Request.Headers["X-Cal-Signature-256"].FirstOrDefault();
            if (!VerifyHmacSha256(body, secret, sig))
            {
                _logger.LogWarning("Cal.com webhook signature mismatch.");
                return Unauthorized();
            }
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var trigger = root.GetProperty("triggerEvent").GetString();
        var payload = root.GetProperty("payload");

        switch (trigger)
        {
            case "BOOKING_CREATED":
                await HandleCalComBookingCreated(payload, ct);
                break;
            case "BOOKING_CANCELLED":
                await HandleCalComBookingCancelled(payload, ct);
                break;
            case "BOOKING_RESCHEDULED":
                await HandleCalComBookingCancelled(payload, ct);  // cancel old
                await HandleCalComBookingCreated(payload, ct);    // create new
                break;
        }

        return Ok();
    }

    private async Task HandleCalComBookingCreated(JsonElement payload, CancellationToken ct)
    {
        var attendees = payload.GetProperty("attendees");
        var attendee  = attendees.EnumerateArray().FirstOrDefault();
        if (attendee.ValueKind == JsonValueKind.Undefined) return;

        var email     = attendee.GetProperty("email").GetString()!;
        var startTime = payload.GetProperty("startTime").GetDateTime();
        var endTime   = payload.GetProperty("endTime").GetDateTime();
        var duration  = (int)(endTime - startTime).TotalMinutes;
        string? meetUrl = null;
        if (payload.TryGetProperty("metadata", out var meta) && meta.TryGetProperty("videoCallUrl", out var vcu))
            meetUrl = vcu.GetString();

        await UpsertAppointment(email, startTime, duration, meetUrl, ct);
    }

    private async Task HandleCalComBookingCancelled(JsonElement payload, CancellationToken ct)
    {
        var attendees = payload.GetProperty("attendees");
        var attendee  = attendees.EnumerateArray().FirstOrDefault();
        if (attendee.ValueKind == JsonValueKind.Undefined) return;

        var email = attendee.GetProperty("email").GetString()!;
        await CancelAppointmentByLeadEmail(email, ct);
    }

    // ─── Calendly ─────────────────────────────────────────────────────────────

    // POST api/webhooks/calendly
    [HttpPost("calendly")]
    public async Task<IActionResult> Calendly(CancellationToken ct)
    {
        var body = await ReadBodyAsync();

        var secret = _config["Webhooks:CalendlySecret"];
        if (!string.IsNullOrEmpty(secret))
        {
            var sigHeader = Request.Headers["Calendly-Webhook-Signature"].FirstOrDefault();
            if (!VerifyCalendlySignature(body, secret, sigHeader))
            {
                _logger.LogWarning("Calendly webhook signature mismatch.");
                return Unauthorized();
            }
        }

        using var doc = JsonDocument.Parse(body);
        var root    = doc.RootElement;
        var evtType = root.GetProperty("event").GetString();
        var payload = root.GetProperty("payload");

        switch (evtType)
        {
            case "invitee.created":
                await HandleCalendlyCreated(payload, ct);
                break;
            case "invitee.canceled":
                await HandleCalendlyCancelled(payload, ct);
                break;
        }

        return Ok();
    }

    private async Task HandleCalendlyCreated(JsonElement payload, CancellationToken ct)
    {
        var email     = payload.GetProperty("invitee").GetProperty("email").GetString()!;
        var scheduled = payload.GetProperty("event");
        var startTime = scheduled.GetProperty("start_time").GetDateTime();
        var endTime   = scheduled.GetProperty("end_time").GetDateTime();
        var duration  = (int)(endTime - startTime).TotalMinutes;
        string? meetUrl = null;
        if (scheduled.TryGetProperty("location", out var loc) && loc.TryGetProperty("join_url", out var jurl))
            meetUrl = jurl.GetString();

        await UpsertAppointment(email, startTime, duration, meetUrl, ct);
    }

    private async Task HandleCalendlyCancelled(JsonElement payload, CancellationToken ct)
    {
        var email = payload.GetProperty("invitee").GetProperty("email").GetString()!;
        await CancelAppointmentByLeadEmail(email, ct);
    }

    // ─── Shared helpers ───────────────────────────────────────────────────────

    private async Task UpsertAppointment(string email, DateTime startTime, int durationMinutes,
        string? meetUrl, CancellationToken ct)
    {
        var lead = await _leads.GetByEmailAsync(email, ct);
        if (lead == null)
        {
            _logger.LogWarning("Calendar webhook: no lead found for email {Email}.", email);
            return;
        }

        var appt = new Appointment
        {
            LeadId          = lead.Id,
            ScheduledAt     = startTime.ToUniversalTime(),
            DurationMinutes = durationMinutes,
            MeetingUrl      = meetUrl,
            IsConfirmed     = true
        };

        await _appointments.AddAsync(appt, ct);

        lead.Status = LeadStatus.AppointmentBooked;
        lead.NextFollowUpAt = null;
        await _leads.UpdateAsync(lead, ct);

        _logger.LogInformation("Appointment created for lead {LeadId} at {Time}.", lead.Id, startTime);
    }

    private async Task CancelAppointmentByLeadEmail(string email, CancellationToken ct)
    {
        var lead = await _leads.GetByEmailAsync(email, ct);
        if (lead == null) return;

        var appointments = await _appointments.GetByLeadIdAsync(lead.Id, ct);
        var upcoming = appointments
            .Where(a => !a.IsCancelled && a.ScheduledAt > DateTime.UtcNow)
            .OrderBy(a => a.ScheduledAt)
            .FirstOrDefault();

        if (upcoming == null) return;

        upcoming.IsCancelled = true;
        await _appointments.UpdateAsync(upcoming, ct);
        _logger.LogInformation("Appointment {ApptId} cancelled for lead {LeadId}.", upcoming.Id, lead.Id);
    }

    private async Task<string> ReadBodyAsync()
    {
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        Request.Body.Position = 0;
        return body;
    }

    private static bool VerifyHmacSha256(string body, string secret, string? signature)
    {
        if (string.IsNullOrEmpty(signature)) return false;
        var key  = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(body);
        var hash = HMACSHA256.HashData(key, data);
        var computed = Convert.ToHexString(hash).ToLowerInvariant();
        // Cal.com sends "sha256=<hex>"
        var received = signature.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? signature[7..]
            : signature;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(received.ToLowerInvariant()));
    }

    private static bool VerifyCalendlySignature(string body, string secret, string? sigHeader)
    {
        // Format: "t=<unix_ts>,v1=<hmac>"
        if (string.IsNullOrEmpty(sigHeader)) return false;
        var parts = sigHeader.Split(',');
        var v1Part = parts.FirstOrDefault(p => p.StartsWith("v1="));
        if (v1Part == null) return false;
        var received = v1Part[3..];
        var tsPart   = parts.FirstOrDefault(p => p.StartsWith("t="));
        var ts       = tsPart?[2..] ?? string.Empty;
        var payload  = $"{ts}.{body}";
        var key      = Encoding.UTF8.GetBytes(secret);
        var data     = Encoding.UTF8.GetBytes(payload);
        var hash     = HMACSHA256.HashData(key, data);
        var computed = Convert.ToHexString(hash).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(received.ToLowerInvariant()));
    }
}
