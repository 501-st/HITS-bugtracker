using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Projects.Dto;

public class CreateProjectDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

internal sealed class NewProjectNameInput(string text) : ProjectNameInput(text)
{
    protected override NewProjectNameRule Rule { get; } = new();
}

internal sealed class NewProjectNameRule : ProjectNameRule
{
    internal override string Normalize(string text) => text.Trim();
}
