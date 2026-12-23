using System.ComponentModel.DataAnnotations;
using BugTracker.Domain.Tickets;

namespace BugTracker.Api.Features.Tickets.Dto;

public class ChangeTicketDto
{
    public required string? AssigneeId { get; set; }

    [EnumDataType(typeof(TicketPriority))]
    public required TicketPriority? Priority { get; set; }

    public required DateOnly? Deadline { get; set; }
}
