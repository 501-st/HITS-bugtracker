using BugTracker.Domain.Tickets;

namespace BugTracker.Api.Features.Tickets.Dto;

public class TicketResponseDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid SoftwareId { get; set; }

    public string? AuthorId { get; set; }

    public string AuthorFullName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Steps { get; set; } = string.Empty;

    public TicketStatus Status { get; set; }

    public string? AssigneeId { get; set; }

    public string? AssigneeFullName { get; set; }

    public TicketPriority? Priority { get; set; }

    public DateOnly? Deadline { get; set; }

    public string? MergeRequestUrl { get; set; }

    public string? ReleaseVersion { get; set; }

    public string? AttachmentName { get; set; }

    public DateTime CreatedAt { get; set; }
}
