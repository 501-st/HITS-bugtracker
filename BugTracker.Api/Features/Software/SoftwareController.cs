using BugTracker.Api.Features.Software.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Api.Features.Software;

[ApiController]
[Authorize]
[Route("api/projects/{projectId}/software")]
public class SoftwareController : ControllerBase
{
    private readonly SoftwareService _softwareService;
    private readonly UserManager<User> _userManager;

    public SoftwareController(SoftwareService softwareService, UserManager<User> userManager)
    {
        _softwareService = softwareService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<SoftwareResponseDto>>> GetAllSoftwareAsync(Guid projectId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (software, error) = await _softwareService.GetAllSoftwareAsync(
            projectId, userId, User.IsInRole("Admin"));

        if (software != null)
        {
            return Ok(software);
        }

        return _softwareService.ToListError(this, error);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SoftwareResponseDto>> CreateSoftwareAsync(
        Guid projectId, CreateSoftwareDto dto)
    {
        var software = await _softwareService.CreateSoftwareAsync(projectId, dto);

        if (software == null)
        {
            return NotFound(new { message = "Project not found" });
        }

        return Ok(software);
    }

    [HttpPatch("{softwareId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SoftwareResponseDto>> ChangeSoftwareNameAsync(
        Guid projectId, Guid softwareId, ChangeSoftwareNameDto dto)
    {
        var software = await _softwareService.ChangeSoftwareNameAsync(
            projectId, softwareId, dto);

        if (software == null)
        {
            return NotFound(new { message = "Software not found" });
        }

        return Ok(software);
    }

    [HttpDelete("{softwareId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteSoftwareAsync(Guid projectId, Guid softwareId)
    {
        var deleted = await _softwareService.DeleteSoftwareAsync(projectId, softwareId);

        if (!deleted)
        {
            return NotFound(new { message = "Software not found" });
        }

        return Ok();
    }
}
