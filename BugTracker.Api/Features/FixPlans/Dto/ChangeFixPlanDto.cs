using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.FixPlans.Dto;

public class ChangeFixPlanDto
{
    [Required]
    public required List<FixPlanItemDto> Items { get; set; }
}
