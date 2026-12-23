namespace BugTracker.Api.Features.Projects.Dto;
public class ProjectResponseDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}