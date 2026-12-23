using Microsoft.AspNetCore.Identity;

namespace BugTracker.Domain.Users;

public class User : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}