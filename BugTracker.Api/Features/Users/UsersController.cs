using BugTracker.Api.Features.Users.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using BugTracker.Domain.Users;

namespace BugTracker.Api.Features.Users;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly UserService _userService;
    private readonly UserManager<User> _userManager;

    public UsersController(UserService userService, UserManager<User> userManager)
    {
        _userService = userService;
        _userManager = userManager;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<ActionResult<List<UserResponseDto>>> GetAllUsersAsync()
    {
        var users = await _userService.GetAllUsersAsync();
        return Ok(users);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<ActionResult<UserResponseDto>> CreateUserAsync(CreateUserDto dto)
    {
        var (result, errors) = await _userService.CreateUserAsync(dto);

        if (result == null)
        {
            return BadRequest(new { errors });
        }

        return Ok(result);
    }

    [Authorize]
    [HttpPatch("{userId}")]
    public async Task<ActionResult<UserResponseDto>> ChangeUserAsync(string userId, ChangeUserDto dto)
    {
        var currentUserId = _userManager.GetUserId(User);

        var isAdmin = User.IsInRole("Admin");

        if (!isAdmin && (currentUserId == null || currentUserId != userId))
        {
            return Forbid();
        }

        var (result, errors) = await _userService.ChangeUserAsync(userId, dto);

        if (errors.Count > 0)
        {
            return BadRequest(new { errors });
        }

        if (result == null)
        {
            return NotFound(new { message = "User not found" });
        }

        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteUserAsync(string userId)
    {
        var currentUserId = _userManager.GetUserId(User);

        if (currentUserId == null || currentUserId == userId)
        {
            return Forbid();
        }

        var result = await _userService.DeleteUserAsync(userId);

        if (result == null)
        {
            return NotFound(new { message = "User not found" });
        }

        if (!result.Succeeded)
        {
            return BadRequest(new { errors = result.Errors });
        }

        return Ok();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponseDto>> GetCurrentUserAsync()
    {
        var user = await _userService.GetCurrentUserAsync(User);

        if (user == null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }
}
