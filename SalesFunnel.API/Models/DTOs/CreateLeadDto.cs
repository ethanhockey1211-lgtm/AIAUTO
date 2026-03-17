using System.ComponentModel.DataAnnotations;
using SalesFunnel.Core.Enums;

namespace SalesFunnel.API.Models.DTOs;

public class CreateLeadDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Phone, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? CompanyName { get; set; }

    public Industry Industry { get; set; } = Industry.Other;
    public string? Source { get; set; }
    public string? UtmCampaign { get; set; }
    public string? UtmMedium { get; set; }
    public string? Notes { get; set; }

    /// <summary>Optionally enroll immediately into a campaign.</summary>
    public Guid? CampaignId { get; set; }
}
