using BugTracker.Api.Features.FixPlans.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Api.Features.FixPlans;

[ApiController]
[Authorize]
[Route("api/projects/{projectId}/fix-plan")]
public class FixPlansController : ControllerBase
{
    private readonly FixPlanService _fixPlanService;
    private readonly UserManager<User> _userManager;

    public FixPlansController(FixPlanService fixPlanService, UserManager<User> userManager)
    {
        _fixPlanService = fixPlanService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<FixPlanResponseDto>> GetFixPlanAsync(Guid projectId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _fixPlanService.GetFixPlanAsync(projectId, userId, User.IsInRole("Admin"));

        if (result != null)
        {
            return Ok(result);
        }

        return _fixPlanService.ToErrorResult(this, error);
    }

    [HttpPut]
    public async Task<ActionResult<FixPlanResponseDto>> ChangeFixPlanAsync(
        Guid projectId, ChangeFixPlanDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _fixPlanService.ChangeFixPlanAsync(projectId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return _fixPlanService.ToErrorResult(this, error);
    }
}
