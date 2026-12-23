using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Software.Dto;

public class ChangeSoftwareNameDto
{
    [Required]
    [MaxLength(100)]
    public string NewName { get; set; } = string.Empty;
}

internal sealed class ChangedSoftwareNameInput(string text) : SoftwareNameInput(text)
{
    protected override ChangedSoftwareNameReader Reader { get; } = new();
}

internal sealed class ChangedSoftwareNameReader : SoftwareNameReader
{
    internal override string ReadName(string text) => text.Trim();
}
