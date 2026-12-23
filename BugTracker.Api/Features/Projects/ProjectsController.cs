using BugTracker.Api.Features.Projects.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Api.Features.Projects;

[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly ProjectService _projectService;
    private readonly UserManager<User> _userManager;

    public ProjectsController(
        ProjectService projectService,
        UserManager<User> userManager)
    {
        _projectService = projectService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProjectResponseDto>>> GetAllProjectsAsync()
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var projects = await _projectService.GetAllProjectsAsync(
            userId, User.IsInRole("Admin"));
        return Ok(projects);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ProjectResponseDto>> CreateProjectAsync(
        CreateProjectDto dto)
    {
        var project = await _projectService.CreateProjectAsync(dto);
        return Ok(project);
    }

    [HttpPatch("{projectId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ProjectResponseDto>> ChangeProjectNameAsync(Guid projectId, ChangeProjectNameDto dto)
    {
        var result = await new ProjectNameForwarder(_projectService).ChangeAsync(projectId, dto);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpDelete("{projectId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProjectAsync(Guid projectId)
    {
        var result = await _projectService.DeleteProjectAsync(projectId);

        return _projectService.ToDeleteResponse(this, result);
    }

    private sealed class ProjectNameForwarder(ProjectService service)
    {
        internal Task<ProjectResponseDto?> ChangeAsync(Guid projectId, ChangeProjectNameDto dto)
            => service.ChangeProjectNameAsync(projectId, dto);
    }
}