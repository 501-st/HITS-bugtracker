using BugTracker.Api.Features.Memberships.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Api.Features.Memberships;

[ApiController]
[Authorize]
[Route("api/projects/{projectId}/members")]
public class MembershipsController : ControllerBase
{
    private readonly MembershipService _membershipService;
    private readonly UserManager<User> _userManager;

    public MembershipsController(
        MembershipService membershipService,
        UserManager<User> userManager)
    {
        _membershipService = membershipService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<MembershipResponseDto>>> GetAllMembershipsAsync(Guid projectId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (memberships, error) = await _membershipService.GetAllMembershipsAsync(
            projectId, userId, User.IsInRole("Admin"));

        if (memberships != null)
        {
            return Ok(memberships);
        }

        return error switch
        {
            MembershipError.ProjectNotFound => NotFound(new { message = "Project not found" }),
            MembershipError.Forbidden => Forbid(),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MembershipResponseDto>> CreateMembershipAsync(
        Guid projectId,
        CreateMembershipDto dto)
    {
        var (membership, error) = await _membershipService.CreateMembershipAsync(projectId, dto);

        if (membership != null)
        {
            return Ok(membership);
        }

        return error switch
        {
            MembershipError.ProjectNotFound => NotFound(new { message = "Project not found" }),
            MembershipError.UserNotFound => NotFound(new { message = "User not found" }),
            MembershipError.AlreadyExists => Conflict(new { message = "User is already a project member" }),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }

    [HttpPatch("{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<MembershipResponseDto>> ChangeMembershipRoleAsync(
        Guid projectId,
        string userId,
        ChangeMembershipRoleDto dto)
    {
        var (membership, error) = await _membershipService.ChangeMembershipRoleAsync(projectId, userId, dto);

        if (membership != null)
        {
            return Ok(membership);
        }

        return error switch
        {
            MembershipError.ProjectNotFound => NotFound(new { message = "Project not found" }),
            MembershipError.MembershipNotFound => NotFound(new { message = "Project member not found" }),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }

    [HttpDelete("{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMembershipAsync(Guid projectId, string userId)
    {
        var error = await _membershipService.DeleteMembershipAsync(projectId, userId);

        return error switch
        {
            null => Ok(),
            MembershipError.ProjectNotFound => NotFound(new { message = "Project not found" }),
            MembershipError.MembershipNotFound => NotFound(new { message = "Project member not found" }),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }
}
