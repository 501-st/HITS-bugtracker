namespace BugTracker.Domain.Tickets;

public class TicketAttachment
{
    public Guid TicketId { get; set; }

    public byte[] Content { get; set; } = [];
}