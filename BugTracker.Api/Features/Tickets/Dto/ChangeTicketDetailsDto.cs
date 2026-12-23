namespace BugTracker.Api.Features.Tickets.Dto;

public class ChangeTicketDetailsDto
{
    public Guid? SoftwareId { get; set; }

    public string? Description { get; set; }

    public string? Steps { get; set; }
}