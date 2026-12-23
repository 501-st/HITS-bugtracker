using BugTracker.Api.Features.Users.Dto;
using BugTracker.Api.Features.Auth.Dto;
using BugTracker.Domain.Users;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace BugTracker.Api.Features.Users;

public class UserService
{
    private readonly UserManager<User> _userManager;
    private readonly BugTrackerDbContext _dbContext;

    public UserService(UserManager<User> userManager, BugTrackerDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    public Task<List<UserResponseDto>> GetAllUsersAsync()
    {
        return _userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.CreatedAt)
            .Select(new UserListView().Fields)
            .ToListAsync();
    }

    public async Task<(UserResponseDto? User, IReadOnlyList<IdentityError> Errors)> CreateUserAsync(
        CreateUserDto dto)
    {
        var user = new User
        {
            UserName = dto.UserName.Trim(),
            Email = dto.Email.Trim(),
            FullName = dto.FullName.Trim()
        };

        var result = await _userManager.CreateAsync(user, dto.Password);

        if (!result.Succeeded)
        {
            return (null, result.Errors.ToList());
        }

        return (new UserResponseDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FullName = user.FullName,
            CreatedAt = user.CreatedAt
        }, []);
    }

    public async Task<(UserResponseDto? User, IReadOnlyList<IdentityError> Errors)> ChangeUserAsync(
       string userId, ChangeUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return (null, []);
        }

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            user.Email = dto.Email.Trim();
        }

        if (!string.IsNullOrWhiteSpace(dto.FullName))
        {
            user.FullName = dto.FullName.Trim();
        }

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            return (UserEditedView.Form(user), []);
        }

        return (null, result.Errors.ToList());
    }

    public async Task<IdentityResult?> DeleteUserAsync(string userId)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(user => user.Id == userId);

        if (user == null)
        {
            return null;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        await PreserveCommentAuthorNamesAsync(userId, user.FullName);

        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return result;
        }

        await transaction.CommitAsync();
        return result;
    }

    private async Task PreserveCommentAuthorNamesAsync(string userId, string authorFullName)
    {
        var comments = await _dbContext.Comments
            .Where(comment => comment.AuthorId == userId)
            .ToListAsync();

        foreach (var comment in comments)
        {
            comment.AuthorFullName = authorFullName;
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task<CurrentUserResponseDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal)
    {
        var user = await _userManager.GetUserAsync(principal);

        if (user == null)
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

    private sealed class UserListView
    {
        internal Expression<Func<User, UserResponseDto>> Fields => user => new UserResponseDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            CreatedAt = user.CreatedAt
        };
    }

    private static class UserEditedView
    {
        internal static UserResponseDto Form(User user) => new()
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            CreatedAt = user.CreatedAt
        };
    }
}
