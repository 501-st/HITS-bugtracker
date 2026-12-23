namespace BugTracker.Api.Features.Users.Dto;

public class CurrentUserResponseDto
{
    public string Id { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string FullName { get; set; } = string.Empty;

    public IList<string> Roles { get; set; } = [];

    public DateTime CreatedAt { get; set; }
}
