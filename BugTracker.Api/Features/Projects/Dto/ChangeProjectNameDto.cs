using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Projects.Dto;

public class ChangeProjectNameDto
{
    [Required]
    [MaxLength(100)]
    public string NewName { get; set; } = string.Empty;
}

internal sealed class ChangedProjectNameInput(string text) : ProjectNameInput(text)
{
    protected override ChangedProjectNameRule Rule { get; } = new();
}

internal sealed class ChangedProjectNameRule : ProjectNameRule
{
    internal override string Normalize(string text) => text.Trim();
}