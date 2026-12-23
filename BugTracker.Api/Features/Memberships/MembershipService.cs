using System.Linq.Expressions;
using BugTracker.Api.Features.Memberships.Dto;
using BugTracker.Domain.Memberships;
using BugTracker.Domain.Tickets;
using BugTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Features.Memberships;

public class MembershipService
{
    private readonly BugTrackerDbContext _dbContext;

    public MembershipService(BugTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> IsMemberAsync(Guid projectId, string userId)
    {
        return _dbContext.Memberships.AnyAsync(member =>
            member.ProjectId == projectId && member.UserId == userId);
    }

    public Task<bool> HasTesterPermissionsAsync(Guid projectId, string userId)
    {
        return _dbContext.Memberships.AnyAsync(member =>
            member.ProjectId == projectId &&
            member.UserId == userId &&
            (member.Role == ProjectRole.Tester || member.Role == ProjectRole.TeamLead));
    }

    public Task<bool> HasTeamLeadPermissionsAsync(Guid projectId, string userId)
    {
        return _dbContext.Memberships.AnyAsync(member =>
            member.ProjectId == projectId &&
            member.UserId == userId &&
            member.Role == ProjectRole.TeamLead);
    }

    public Task<bool> HasDeveloperPermissionsAsync(Guid projectId, string userId)
    {
        return _dbContext.Memberships.AnyAsync(member =>
            member.ProjectId == projectId &&
            member.UserId == userId &&
            (member.Role == ProjectRole.Developer || member.Role == ProjectRole.TeamLead));
    }

    public async Task<bool> HasStatusChangePermissionsAsync(
        Guid projectId, string userId, string? assigneeId, TicketStatus nextStatus)
    {
        var requiresDeveloperPermissions = nextStatus == TicketStatus.InProgress || nextStatus == TicketStatus.Fixed;

        if (requiresDeveloperPermissions)
        {
            var hasDeveloperPermissions = await HasDeveloperPermissionsAsync(projectId, userId);
            return hasDeveloperPermissions && assigneeId == userId;
        }

        return await HasTesterPermissionsAsync(projectId, userId);
    }

    public async Task<(List<MembershipResponseDto>?, MembershipError?)> GetAllMembershipsAsync(
        Guid projectId, string userId, bool isAdmin)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, MembershipError.ProjectNotFound);
        }

        if (!isAdmin)
        {
            var isMember = await IsMemberAsync(projectId, userId);

            if (!isMember)
            {
                return (null, MembershipError.Forbidden);
            }
        }

        var memberships = await _dbContext.Memberships
            .AsNoTracking()
            .Where(membership => membership.ProjectId == projectId)
            .Select(MembershipListProjection.Selector)
            .OrderBy(member => member.CreatedAt)
            .ToListAsync();

        return (memberships, null);
    }

    public async Task<(MembershipResponseDto?, MembershipError?)> CreateMembershipAsync(
        Guid projectId,
        CreateMembershipDto dto)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, MembershipError.ProjectNotFound);
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(user => user.Id == dto.UserId);

        if (user == null)
        {
            return (null, MembershipError.UserNotFound);
        }

        var membershipExists = await _dbContext.Memberships.AnyAsync(member =>
            member.ProjectId == projectId && member.UserId == dto.UserId);

        if (membershipExists)
        {
            return (null, MembershipError.AlreadyExists);
        }

        var membership = new Membership
        {
            ProjectId = projectId,
            UserId = dto.UserId,
            Role = (ProjectRole)dto.Role!,
            User = user
        };

        _dbContext.Memberships.Add(membership);
        await _dbContext.SaveChangesAsync();

        return (new MembershipResponseForwarder().GetRow(membership), null);
    }

    public async Task<(MembershipResponseDto?, MembershipError?)> ChangeMembershipRoleAsync(
        Guid projectId,
        string userId,
        ChangeMembershipRoleDto dto)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, MembershipError.ProjectNotFound);
        }

        var membership = await _dbContext.Memberships
            .Include(member => member.User)
            .SingleOrDefaultAsync(member =>
                member.ProjectId == projectId && member.UserId == userId);

        if (membership == null)
        {
            return (null, MembershipError.MembershipNotFound);
        }

        var roleCode = (int)(ProjectRole)dto.Role!;
        WriteRole(membership, roleCode);

        if (membership.Role == ProjectRole.Tester)
        {
            await ClearAssignmentsAsync(projectId, userId);
        }

        await _dbContext.SaveChangesAsync();

        return (MembershipWriteProjection.Build(membership), null);
    }

    public async Task<MembershipError?> DeleteMembershipAsync(Guid projectId, string userId)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return MembershipError.ProjectNotFound;
        }

        var membership = await _dbContext.Memberships
            .SingleOrDefaultAsync(member =>
                member.ProjectId == projectId && member.UserId == userId);

        if (membership == null)
        {
            return MembershipError.MembershipNotFound;
        }

        await ClearAssignmentsAsync(projectId, userId);
        _dbContext.Memberships.Remove(membership);
        await _dbContext.SaveChangesAsync();

        return null;
    }

    private async Task ClearAssignmentsAsync(Guid projectId, string userId)
    {
        var tickets = await _dbContext.Tickets
            .Where(ticket => ticket.ProjectId == projectId && ticket.AssigneeId == userId)
            .ToListAsync();

        foreach (var ticket in tickets)
        {
            ticket.AssigneeId = null;
        }
    }

    private static void WriteRole(Membership membership, int roleCode)
    {
        membership.Role = (ProjectRole)roleCode;
    }

    private static class MembershipListProjection
    {
        internal static Expression<Func<Membership, MembershipResponseDto>> Selector { get; } =
            member => new MembershipResponseDto
            {
                CreatedAt = member.CreatedAt,
                Email = member.User.Email,
                FullName = member.User.FullName,
                ProjectId = member.ProjectId,
                Role = member.Role,
                UserId = member.UserId,
                UserName = member.User.UserName ?? string.Empty
            };
    }

    private static class MembershipWriteProjection
    {
        internal static MembershipResponseDto Build(Membership membership)
        {
            return new MembershipResponseDto
            {
                CreatedAt = membership.CreatedAt,
                Email = membership.User.Email,
                FullName = membership.User.FullName,
                ProjectId = membership.ProjectId,
                Role = membership.Role,
                UserId = membership.UserId,
                UserName = membership.User.UserName ?? string.Empty
            };
        }
    }

    private sealed class MembershipResponseForwarder
    {
        internal MembershipResponseDto GetRow(Membership membership) => MembershipWriteProjection.Build(membership);
    }
}
