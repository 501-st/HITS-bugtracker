using BugTracker.Domain.Users;

namespace BugTracker.Domain.Tickets;

public class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProjectId { get; set; }

    public Guid SoftwareId { get; set; }

    public string? AuthorId { get; set; }

    public string AuthorFullName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Steps { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.New;

    public string? AssigneeId { get; set; }

    public User? Assignee { get; set; }

    public TicketPriority? Priority { get; set; }

    public DateOnly? Deadline { get; set; }

    public string? MergeRequestUrl { get; set; }

    public string? ReleaseVersion { get; set; }

    public string? AttachmentName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
