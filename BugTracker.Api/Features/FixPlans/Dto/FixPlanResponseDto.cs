namespace BugTracker.Api.Features.FixPlans.Dto;

public class FixPlanResponseDto
{
    public Guid ProjectId { get; set; }

    public List<FixPlanGroupResponseDto> Groups { get; set; } = [];
}
