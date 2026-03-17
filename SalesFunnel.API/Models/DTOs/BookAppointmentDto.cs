using System.ComponentModel.DataAnnotations;

namespace SalesFunnel.API.Models.DTOs;

public class BookAppointmentDto
{
    [Required]
    public Guid LeadId { get; set; }

    [Required]
    public DateTime ScheduledAt { get; set; }

    public int DurationMinutes { get; set; } = 30;
    public string? MeetingUrl { get; set; }
    public string? Notes { get; set; }
}
