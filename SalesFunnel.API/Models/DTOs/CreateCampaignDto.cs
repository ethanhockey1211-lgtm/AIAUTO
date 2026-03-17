using System.ComponentModel.DataAnnotations;
using SalesFunnel.Core.Enums;

namespace SalesFunnel.API.Models.DTOs;

public class CreateCampaignDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    public Industry TargetIndustry { get; set; } = Industry.Other;
    public List<CreateSequenceStepDto> Steps { get; set; } = new();
}

public class CreateSequenceStepDto
{
    [Required]
    public int StepOrder { get; set; }
    public ChannelType Channel { get; set; } = ChannelType.Email;
    public int DelayHours { get; set; } = 24;

    [Required, MaxLength(300)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string BodyTemplate { get; set; } = string.Empty;
    public bool OnlyIfNoReply { get; set; } = true;
}
