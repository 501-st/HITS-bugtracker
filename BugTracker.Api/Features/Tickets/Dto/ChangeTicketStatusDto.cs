using System.ComponentModel.DataAnnotations;
using BugTracker.Domain.Tickets;

namespace BugTracker.Api.Features.Tickets.Dto;

public class ChangeTicketStatusDto
{
    [EnumDataType(typeof(TicketStatus))]
    public required TicketStatus Status { get; set; }

    [Url]
    [MaxLength(2048)]
    public string? MergeRequestUrl { get; set; }

    [MaxLength(100)]
    public string? ReleaseVersion { get; set; }
}
