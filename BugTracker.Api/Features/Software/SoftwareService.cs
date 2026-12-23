using System.Linq.Expressions;
using BugTracker.Api.Features.Software.Dto;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SoftwareEntity = BugTracker.Domain.Software.Software;
using BugTracker.Api.Features.Memberships;

namespace BugTracker.Api.Features.Software;

public class SoftwareService
{
    private readonly BugTrackerDbContext _dbContext;

    private readonly MembershipService _membershipService;

    public SoftwareService(BugTrackerDbContext dbContext, MembershipService membershipService)
    {
        _dbContext = dbContext;
        _membershipService = membershipService;
    }

    public async Task<(List<SoftwareResponseDto>?, SoftwareError?)> GetAllSoftwareAsync(Guid projectId, string userId, bool isAdmin)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, SoftwareError.ProjectNotFound);
        }

        if (!isAdmin)
        {
            var isMember = await _membershipService.IsMemberAsync(projectId, userId);

            if (!isMember)
            {
                return (null, SoftwareError.Forbidden);
            }
        }

        var softwares = await _dbContext.Software
            .AsNoTracking()
            .Where(software => software.ProjectId == projectId)
            .OrderBy(new SoftwareAgeKey().GetKey())
            .Select(SoftwareListRows.GetSelector())
            .ToListAsync();

        return (softwares, null);
    }

    public async Task<SoftwareResponseDto?> CreateSoftwareAsync(
        Guid projectId, CreateSoftwareDto dto)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return null;
        }

        var software = new SoftwareEntity
        {
            ProjectId = projectId,
            Name = new NewSoftwareNameInput(dto.Name).Read()
        };

        _dbContext.Software.Add(software);
        await _dbContext.SaveChangesAsync();

        return SoftwareWriteRow.FromValues(software.Id, software.ProjectId, software.Name, software.CreatedAt);
    }

    public async Task<SoftwareResponseDto?> ChangeSoftwareNameAsync(
        Guid projectId, Guid softwareId, ChangeSoftwareNameDto dto)
    {
        var software = await _dbContext.Software
            .FirstOrDefaultAsync(software =>
                software.Id == softwareId && software.ProjectId == projectId);

        if (software == null)
        {
            return null;
        }

        software.Name = new ChangedSoftwareNameInput(dto.NewName).Read();
        await _dbContext.SaveChangesAsync();

        return SoftwareWriteRow.FromValues(software.Id, software.ProjectId, software.Name, software.CreatedAt);
    }

    public async Task<bool> DeleteSoftwareAsync(Guid projectId, Guid softwareId)
    {
        var software = await _dbContext.Software
            .FirstOrDefaultAsync(software =>
                software.Id == softwareId && software.ProjectId == projectId);

        if (software == null)
        {
            return false;
        }

        _dbContext.Software.Remove(software);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    internal ActionResult ToListError(ControllerBase controller, SoftwareError? error)
    {
        return error switch
        {
            SoftwareError.Forbidden => controller.Forbid(),
            SoftwareError.ProjectNotFound => controller.NotFound(new { message = "Project not found" }),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }
}

internal static class SoftwareListRows
{
    internal static Expression<Func<SoftwareEntity, SoftwareResponseDto>> GetSelector() =>
        software => new SoftwareResponseDto
        {
            Id = software.Id,
            ProjectId = software.ProjectId,
            Name = software.Name,
            CreatedAt = software.CreatedAt
        };
}

internal static class SoftwareWriteRow
{
    internal static SoftwareResponseDto FromValues(Guid id, Guid projectId, string name, DateTime createdAt)
    {
        return new SoftwareResponseDto { Id = id, ProjectId = projectId, Name = name, CreatedAt = createdAt };
    }
}

internal sealed class SoftwareAgeKey
{
    internal Expression<Func<SoftwareEntity, DateTime>> GetKey() => software => software.CreatedAt;
}

internal abstract class SoftwareNameInput(string text)
{
    protected abstract SoftwareNameReader Reader { get; }

    internal string Read() => Reader.ReadName(text);
}

internal abstract class SoftwareNameReader
{
    internal abstract string ReadName(string text);
}
