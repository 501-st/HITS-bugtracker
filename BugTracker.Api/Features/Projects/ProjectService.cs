using System.Linq.Expressions;
using BugTracker.Api.Features.Projects.Dto;
using BugTracker.Domain.FixPlans;
using BugTracker.Domain.Projects;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Features.Projects;

public class ProjectService
{
    private readonly BugTrackerDbContext _dbContext;

    public ProjectService(BugTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ProjectResponseDto>> GetAllProjectsAsync(string userId, bool isAdmin)
    {
        var projects = _dbContext.Projects.AsNoTracking();

        if (!isAdmin)
        {
            projects = projects.Where(project => _dbContext.Memberships.Any(member =>
                member.ProjectId == project.Id && member.UserId == userId));
        }

        return projects
            .OrderBy(project => project.CreatedAt)
            .Select(ProjectListFormatter.GetSelector())
            .ToListAsync();
    }

    public async Task<ProjectResponseDto> CreateProjectAsync(CreateProjectDto dto)
    {
        var project = new Project
        {
            Name = new NewProjectNameInput(dto.Name).Prepare(),
        };

        _dbContext.Projects.Add(project);

        var write = new ProjectWrite(project);
        write.IncludeInitialFixPlan();
        return await SaveProjectAsync(write);
    }

    public async Task<ProjectResponseDto?> ChangeProjectNameAsync(Guid projectId, ChangeProjectNameDto dto)
    {
        var project = await _dbContext.Projects.FindAsync(projectId);

        if (project == null)
        {
            return null;
        }

        project.Name = new ChangedProjectNameInput(dto.NewName).Prepare();

        return await SaveProjectAsync(new ProjectWrite(project));
    }

    public async Task<bool> DeleteProjectAsync(Guid projectId)
    {
        var project = await _dbContext.Projects.FindAsync(projectId);

        if (project == null)
        {
            return false;
        }

        _dbContext.Projects.Remove(project);
        await _dbContext.SaveChangesAsync();

        return true;
    }

    internal IActionResult ToDeleteResponse(ControllerBase controller, bool result)
    {
        if (result)
        {
            return controller.Ok();
        }

        return controller.NotFound();
    }

    private async Task<ProjectResponseDto> SaveProjectAsync(ProjectWrite write)
    {
        write.AddInitialFixPlan(_dbContext);
        await _dbContext.SaveChangesAsync();

        var project = write.Project;
        return SavedProjectFormatter.Assemble(project.Id, project.Name, project.CreatedAt);
    }

    private static class ProjectListFormatter
    {
        internal static Expression<Func<Project, ProjectResponseDto>> GetSelector()
        {
            return project => new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                CreatedAt = project.CreatedAt
            };
        }
    }

    private static class SavedProjectFormatter
    {
        internal static ProjectResponseDto Assemble(Guid id, string name, DateTime createdAt)
        {
            return new ProjectResponseDto { Id = id, Name = name, CreatedAt = createdAt };
        }
    }

    private sealed class ProjectWrite(Project project)
    {
        private FixPlan? _initialPlan;

        internal Project Project { get; } = project;

        internal void IncludeInitialFixPlan()
        {
            _initialPlan = new ProjectFixPlanFactory().Create(Project.Id);
        }

        internal void AddInitialFixPlan(BugTrackerDbContext dbContext)
        {
            if (_initialPlan is { } plan)
            {
                dbContext.FixPlans.Add(plan);
            }
        }
    }

    private sealed class ProjectFixPlanFactory
    {
        internal FixPlan Create(Guid projectId) => new() { ProjectId = projectId };
    }
}

internal abstract class ProjectNameInput(string text)
{
    protected abstract ProjectNameRule Rule { get; }

    internal string Prepare() => Rule.Normalize(text);
}

internal abstract class ProjectNameRule
{
    internal abstract string Normalize(string text);
}