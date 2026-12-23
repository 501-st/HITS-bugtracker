using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BugTracker.Api.Features.Users;

public class DefaultUserSeeder
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<User> _userManager;
    private readonly DefaultUsersSeederOptions _options;

    public DefaultUserSeeder(
        RoleManager<IdentityRole> roleManager,
        UserManager<User> userManager,
        IOptions<DefaultUsersSeederOptions> options)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _options = options.Value;
    }

    public async Task SeedAsync()
    {
        if (!_options.IsEnabled)
        {
            return;
        }

        foreach (var defaultUser in _options.DefaultUsers)
        {
            await SeedUserAsync(defaultUser);
        }
    }

    private async Task SeedUserAsync(DefaultUserOptions options)
    {
        var user = await GetOrCreateUserAsync(options);

        foreach (var role in options.Roles.Distinct())
        {
            await EnsureRoleExistsAsync(role);

            var isInRole = await _userManager.IsInRoleAsync(user, role);

            if (!isInRole)
            {
                var assignResult = await _userManager.AddToRoleAsync(user, role);

                EnsureSucceeded(
                    assignResult,
                    $"Could not assign role '{role}' to user '{options.UserName}'.");
            }
        }
    }

    private async Task<User> GetOrCreateUserAsync(DefaultUserOptions options)
    {
        var user = await _userManager.FindByNameAsync(options.UserName);

        if (user != null)
        {
            return user;
        }

        user = new User
        {
            UserName = options.UserName,
            Email = options.Email,
            FullName = options.FullName
        };

        var createResult = await _userManager.CreateAsync(user, options.Password);

        EnsureSucceeded(
            createResult,
            $"Could not create default user '{options.UserName}'.");

        return user;
    }

    private async Task EnsureRoleExistsAsync(string role)
    {
        var roleExists = await _roleManager.RoleExistsAsync(role);

        if (roleExists)
        {
            return;
        }

        var roleResult = await _roleManager.CreateAsync(new IdentityRole(role));

        EnsureSucceeded(roleResult, $"Could not create role '{role}'.");
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(error => $"{error.Code}: {error.Description}"));

        throw new InvalidOperationException($"{message} {errors}");
    }
}
