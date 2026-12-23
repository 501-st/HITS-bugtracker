namespace BugTracker.Api.Features.Comments.Dto;

public class CommentResponseDto
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public string? AuthorId { get; set; }

    public string AuthorFullName { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
