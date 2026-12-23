using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Users.Dto;

public class ChangeUserDto
{
    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? FullName { get; set; }
}
