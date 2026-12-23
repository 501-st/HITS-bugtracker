using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Comments.Dto;

public class CreateCommentDto
{
    [Required]
    [MaxLength(1000)]
    public string Text { get; set; } = string.Empty;
}

internal sealed class CreatedCommentBody(string text) : CommentBody(text)
{
    protected override CreatedCommentBodyRule Rule { get; } = new();
}

internal sealed class CreatedCommentBodyRule : CommentBodyRule
{
    internal override string Normalize(string text) => text.Trim();
}
