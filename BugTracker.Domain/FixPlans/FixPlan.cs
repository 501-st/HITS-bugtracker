namespace BugTracker.Domain.FixPlans;

public class FixPlan
{
    public Guid ProjectId { get; set; }

    public List<FixPlanItem> Items { get; set; } = [];
}