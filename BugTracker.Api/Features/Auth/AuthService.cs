using BugTracker.Api.Features.Auth.Dto;
using BugTracker.Api.Features.Users.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace BugTracker.Api.Features.Auth;

public class AuthService
{
    private readonly SignInManager<User> _signInManager;
    private readonly UserManager<User> _userManager;

    public AuthService(
        SignInManager<User> signInManager,
        UserManager<User> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    public async Task<CurrentUserResponseDto?> LoginAsync(LoginDto dto)
    {
        var user = await _userManager.FindByNameAsync(dto.UserName);

        if (user == null)
        {
            return null;
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            dto.Password,
            isPersistent: true,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            return null;
        }

        return new CurrentUserResponseDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            FullName = user.FullName,
            Roles = await _userManager.GetRolesAsync(user),
            CreatedAt = user.CreatedAt
        };
    }

    public Task LogoutAsync()
    {
        return _signInManager.SignOutAsync();
    }
}
