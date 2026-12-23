namespace BugTracker.Api.Features.Tickets.Dto;

public class ChangeTicketAttachmentDto : ChangeTicketDetailsDto
{
    public IFormFile? Attachment { get; set; }

    public bool RemoveAttachment { get; set; }
}