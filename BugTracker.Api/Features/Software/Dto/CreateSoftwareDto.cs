using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Software.Dto;

public class CreateSoftwareDto
{
    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }
}

internal sealed class NewSoftwareNameInput(string text) : SoftwareNameInput(text)
{
    protected override NewSoftwareNameReader Reader { get; } = new();
}

internal sealed class NewSoftwareNameReader : SoftwareNameReader
{
    internal override string ReadName(string text) => text.Trim();
}
