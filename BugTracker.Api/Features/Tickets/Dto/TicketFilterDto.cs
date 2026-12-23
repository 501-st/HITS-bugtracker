using System.ComponentModel.DataAnnotations;
using BugTracker.Domain.Tickets;

namespace BugTracker.Api.Features.Tickets.Dto;

public class TicketFilterDto
{
    public Guid? SoftwareId { get; set; }

    [EnumDataType(typeof(TicketStatus))]
    public TicketStatus? Status { get; set; }

    [EnumDataType(typeof(TicketPriority))]
    public TicketPriority? Priority { get; set; }

    public string? AssigneeId { get; set; }

    public DateOnly? DeadlineFrom { get; set; }

    public DateOnly? DeadlineTo { get; set; }
}
