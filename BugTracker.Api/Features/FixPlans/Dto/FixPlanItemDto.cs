using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.FixPlans.Dto;

public class FixPlanItemDto
{
    public required Guid TicketId { get; set; }

    [MaxLength(1000)]
    public string? Reason { get; set; }
}
