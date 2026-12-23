using BugTracker.Api.Features.Tickets.Dto;

namespace BugTracker.Api.Features.FixPlans.Dto;

public class FixPlanItemResponseDto
{
    public required TicketResponseDto Ticket { get; set; }

    public string? Reason { get; set; }
}
