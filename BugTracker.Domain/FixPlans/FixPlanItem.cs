using BugTracker.Domain.Tickets;

namespace BugTracker.Domain.FixPlans;

public class FixPlanItem
{
    public Guid FixPlanId { get; set; }

    public Guid TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public string? Reason { get; set; }
}
