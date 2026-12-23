using System.ComponentModel.DataAnnotations;
using BugTracker.Domain.Memberships;

namespace BugTracker.Api.Features.Memberships.Dto;

public class CreateMembershipDto
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(ProjectRole))]
    public ProjectRole? Role { get; set; }
}
