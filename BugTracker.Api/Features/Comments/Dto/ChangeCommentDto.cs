using System.ComponentModel.DataAnnotations;

namespace BugTracker.Api.Features.Comments.Dto;

public class ChangeCommentDto
{
    [Required]
    [MaxLength(1000)]
    public string Text { get; set; } = string.Empty;
}

internal sealed class RevisedCommentBody(string text) : CommentBody(text)
{
    protected override RevisedCommentBodyRule Rule { get; } = new();
}

internal sealed class RevisedCommentBodyRule : CommentBodyRule
{
    internal override string Normalize(string text) => text.Trim();
}
