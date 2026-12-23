using BugTracker.Api.Features.Tickets.Dto;
using BugTracker.Domain.Tickets;
using BugTracker.Domain.Users;

namespace BugTracker.Api.Features.Tickets;

static class TicketMapping
{
    public static TicketResponseDto ToResponseDto(Ticket ticket)
    {
        var planning = MakePlanningData(ticket.AssigneeId, ticket.Assignee, ticket.Priority, ticket.Deadline);
        return new TicketResponseDto
        {
            Id = ticket.Id,
            ProjectId = ticket.ProjectId,
            SoftwareId = ticket.SoftwareId,
            AuthorId = ticket.AuthorId,
            AuthorFullName = ticket.AuthorFullName,
            Description = ticket.Description,
            Steps = ticket.Steps,
            Status = ticket.Status,
            AssigneeId = planning.AssigneeId,
            AssigneeFullName = planning.AssigneeFullName,
            Priority = planning.Priority,
            Deadline = planning.Deadline,
            MergeRequestUrl = ticket.MergeRequestUrl,
            ReleaseVersion = ticket.ReleaseVersion,
            AttachmentName = ticket.AttachmentName,
            CreatedAt = ticket.CreatedAt
        };
    }

    internal static void WritePlanningFields(
        Ticket ticket, string? assigneeId, User? assignee, TicketPriority? priority, DateOnly? deadline)
    {
        ticket.AssigneeId = assigneeId;
        ticket.Assignee = assignee;
        ticket.Priority = priority;
        ticket.Deadline = deadline;
    }

    private static TicketPlanningData MakePlanningData(
        string? assigneeId, User? assignee, TicketPriority? priority, DateOnly? deadline)
    {
        return new TicketPlanningData
        {
            AssigneeId = assigneeId,
            AssigneeFullName = assignee?.FullName,
            Priority = priority,
            Deadline = deadline
        };
    }

    private sealed class TicketPlanningData
    {
        internal string? AssigneeId { get; set; }
        internal string? AssigneeFullName { get; set; }
        internal TicketPriority? Priority { get; set; }
        internal DateOnly? Deadline { get; set; }
    }
}
