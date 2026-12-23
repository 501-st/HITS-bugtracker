using BugTracker.Api.Features.Comments.Dto;
using BugTracker.Api.Features.Memberships;
using BugTracker.Domain.Comments;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Features.Comments;

public class CommentService
{
    private readonly BugTrackerDbContext _dbContext;
    private readonly MembershipService _membershipService;

    public CommentService(
        BugTrackerDbContext dbContext,
        MembershipService membershipService)
    {
        _dbContext = dbContext;
        _membershipService = membershipService;
    }

    public async Task<(List<CommentResponseDto>? Comments, CommentError? Error)> GetAllCommentsAsync(
        Guid projectId, Guid ticketId, string userId, bool isAdmin)
    {
        var error = await CheckTicketAccessAsync(projectId, ticketId, userId, isAdmin);

        if (error != null)
        {
            return (null, error);
        }

        var comments = await _dbContext.Comments
            .AsNoTracking()
            .Include(comment => comment.Author)
            .Where(comment => comment.TicketId == ticketId)
            .OrderBy(comment => comment.CreatedAt)
            .ToListAsync();

        return (comments.Select(ToResponseDto).ToList(), null);
    }

    public async Task<(CommentResponseDto? Comment, CommentError? Error)> CreateCommentAsync(
        Guid projectId, Guid ticketId, string userId, CreateCommentDto dto)
    {
        var error = await CheckTicketAccessAsync(projectId, ticketId, userId, false);

        if (error != null)
        {
            return (null, error);
        }

        var author = await _dbContext.Users
            .FirstOrDefaultAsync(user => user.Id == userId);

        if (author == null)
        {
            return (null, CommentError.UserNotFound);
        }

        var comment = new Comment
        {
            TicketId = ticketId,
            AuthorId = userId,
            Author = author,
            AuthorFullName = author.FullName,
            Text = new CreatedCommentBody(dto.Text).Prepare()
        };

        _dbContext.Comments.Add(comment);
        await _dbContext.SaveChangesAsync();

        return (ToResponseDto(comment), null);
    }

    public async Task PreserveCommentAuthorNamesAsync(string userId, string authorFullName)
    {
        var comments = await _dbContext.Comments
            .Where(comment => comment.AuthorId == userId)
            .ToListAsync();

        foreach (var comment in comments)
        {
            comment.AuthorFullName = authorFullName;
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task<(CommentResponseDto? Comment, CommentError? Error)> ChangeCommentAsync(
        Guid projectId, Guid ticketId, Guid commentId, string userId, ChangeCommentDto dto)
    {
        var error = await CheckTicketAccessAsync(projectId, ticketId, userId, false);

        if (error != null)
        {
            return (null, error);
        }

        var comment = await _dbContext.Comments
            .Include(comment => comment.Author)
            .FirstOrDefaultAsync(comment =>
                comment.Id == commentId &&
                comment.TicketId == ticketId);

        if (comment == null)
        {
            return (null, CommentError.CommentNotFound);
        }

        if (comment.AuthorId != userId)
        {
            return (null, CommentError.Forbidden);
        }

        comment.Text = new RevisedCommentBody(dto.Text).Prepare();
        comment.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return (ToResponseDto(comment), null);
    }

    public async Task<CommentError?> DeleteCommentAsync(
        Guid projectId, Guid ticketId, Guid commentId, string userId, bool isAdmin)
    {
        var error = await CheckTicketAccessAsync(projectId, ticketId, userId, isAdmin);

        if (error != null)
        {
            return error;
        }

        var comment = await _dbContext.Comments
            .FirstOrDefaultAsync(comment =>
                comment.Id == commentId &&
                comment.TicketId == ticketId);

        if (comment == null)
        {
            return CommentError.CommentNotFound;
        }

        if (!isAdmin && comment.AuthorId != userId)
        {
            return CommentError.Forbidden;
        }

        _dbContext.Comments.Remove(comment);
        await _dbContext.SaveChangesAsync();

        return null;
    }

    private async Task<CommentError?> CheckTicketAccessAsync(
        Guid projectId, Guid ticketId, string userId, bool isAdmin)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return CommentError.ProjectNotFound;
        }

        if (!isAdmin)
        {
            var isMember = await _membershipService.IsMemberAsync(projectId, userId);

            if (!isMember)
            {
                return CommentError.Forbidden;
            }
        }

        var ticketExists = await _dbContext.Tickets.AnyAsync(ticket =>
            ticket.ProjectId == projectId && ticket.Id == ticketId);

        if (!ticketExists)
        {
            return CommentError.TicketNotFound;
        }

        return null;
    }

    internal ActionResult ToErrorResult(ControllerBase controller, CommentError? error)
    {
        return error switch
        {
            CommentError.ProjectNotFound => controller.NotFound(new { message = "Project not found" }),
            CommentError.TicketNotFound => controller.NotFound(new { message = "Ticket not found" }),
            CommentError.CommentNotFound => controller.NotFound(new { message = "Comment not found" }),
            CommentError.UserNotFound => controller.Unauthorized(new { message = "User not found" }),
            CommentError.Forbidden => controller.Forbid(),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }

    private static CommentResponseDto ToResponseDto(Comment comment)
    {
        var author = new CommentAuthorData
        {
            Id = comment.AuthorId,
            AccountName = comment.Author?.FullName,
            SavedName = comment.AuthorFullName
        };
        var timing = new CommentTiming(comment.CreatedAt);
        if (comment.UpdatedAt is DateTime updatedAt)
        {
            timing.StageEdit(updatedAt);
        }

        var response = new CommentResponseDto
        {
            Id = comment.Id,
            TicketId = comment.TicketId,
            AuthorId = author.Id,
            AuthorFullName = author.AccountName ?? author.SavedName,
            Text = comment.Text
        };

        timing.ApplyTo(response);
        return response;
    }

    private sealed class CommentAuthorData
    {
        internal string? Id { get; set; }
        internal string? AccountName { get; set; }
        internal required string SavedName { get; set; }
    }

    private sealed class CommentTiming(DateTime createdAt)
    {
        private DateTime? _editTime;

        internal void StageEdit(DateTime editedAt) => _editTime = editedAt;

        internal void ApplyTo(CommentResponseDto response)
        {
            response.CreatedAt = createdAt;
            response.UpdatedAt = _editTime;
        }
    }
}

internal abstract class CommentBody(string text)
{
    protected abstract CommentBodyRule Rule { get; }

    internal string Prepare() => Rule.Normalize(text);
}

internal abstract class CommentBodyRule
{
    internal abstract string Normalize(string text);
}
