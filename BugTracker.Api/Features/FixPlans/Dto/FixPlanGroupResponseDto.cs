using BugTracker.Domain.Tickets;

namespace BugTracker.Api.Features.FixPlans.Dto;

public class FixPlanGroupResponseDto
{
    public TicketPriority? Priority { get; set; }

    public List<FixPlanItemResponseDto> Items { get; set; } = [];
}
