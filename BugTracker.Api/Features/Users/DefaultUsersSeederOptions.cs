namespace BugTracker.Api.Features.Users;

public class DefaultUsersSeederOptions
{
    public bool IsEnabled { get; set; }

    public List<DefaultUserOptions> DefaultUsers { get; set; } = [];
}

public class DefaultUserOptions
{
    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public List<string> Roles { get; set; } = [];
}
