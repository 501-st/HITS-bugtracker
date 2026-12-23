using System.ComponentModel.DataAnnotations;
using BugTracker.Domain.Memberships;

namespace BugTracker.Api.Features.Memberships.Dto;

public class ChangeMembershipRoleDto
{
    [Required]
    [EnumDataType(typeof(ProjectRole))]
    public ProjectRole? Role { get; set; }
}
