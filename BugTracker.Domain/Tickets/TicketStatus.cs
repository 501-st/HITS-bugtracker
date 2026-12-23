namespace BugTracker.Domain.Tickets;

public enum TicketStatus
{
    New = 1,
    InProgress = 2,
    Fixed = 3,
    OnReview = 4,
    NeedsRework = 5,
    Closed = 6
}
