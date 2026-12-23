using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Tickets.Dto;

public class CreateTicketDto
{
    public required Guid SoftwareId { get; set; }

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string Steps { get; set; } = string.Empty;
}
