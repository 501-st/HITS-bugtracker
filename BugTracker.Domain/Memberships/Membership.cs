using BugTracker.Domain.Users;

namespace BugTracker.Domain.Memberships;

public class Membership
{
    public Guid ProjectId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ProjectRole Role { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
