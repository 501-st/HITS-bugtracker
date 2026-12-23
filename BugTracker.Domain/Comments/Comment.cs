using BugTracker.Domain.Users;

namespace BugTracker.Domain.Comments;

public class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TicketId { get; set; }

    public string? AuthorId { get; set; }

    public User? Author { get; set; }

    public string AuthorFullName { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
