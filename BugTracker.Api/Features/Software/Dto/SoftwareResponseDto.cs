namespace BugTracker.Api.Features.Software.Dto;

public class SoftwareResponseDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
