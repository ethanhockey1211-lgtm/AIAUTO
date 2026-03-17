using System.ComponentModel.DataAnnotations;
using SalesFunnel.Core.Enums;

namespace SalesFunnel.API.Models.DTOs;

public class UpdateLeadStatusDto
{
    [Required]
    public LeadStatus Status { get; set; }
    public string? Notes { get; set; }
}
