using BugTracker.Domain.Memberships;

namespace BugTracker.Api.Features.Memberships.Dto;

public class MembershipResponseDto
{
    public Guid ProjectId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string FullName { get; set; } = string.Empty;

    public ProjectRole Role { get; set; }

    public DateTime CreatedAt { get; set; }
}
