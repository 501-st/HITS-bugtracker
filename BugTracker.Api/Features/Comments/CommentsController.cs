using BugTracker.Api.Features.Comments.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Api.Features.Comments;

[ApiController]
[Authorize]
[Route("api/projects/{projectId}/tickets/{ticketId}/comments")]
public class CommentsController : ControllerBase
{
    private readonly CommentService _commentService;
    private readonly UserManager<User> _userManager;

    public CommentsController(
        CommentService commentService,
        UserManager<User> userManager)
    {
        _commentService = commentService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<CommentResponseDto>>> GetAllCommentsAsync(
        Guid projectId, Guid ticketId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _commentService.GetAllCommentsAsync(
            projectId, ticketId, userId, User.IsInRole("Admin"));

        if (result != null)
        {
            return Ok(result);
        }

        return _commentService.ToErrorResult(this, error);
    }

    [HttpPost]
    public async Task<ActionResult<CommentResponseDto>> CreateCommentAsync(
        Guid projectId, Guid ticketId, CreateCommentDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _commentService.CreateCommentAsync(projectId, ticketId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return _commentService.ToErrorResult(this, error);
    }

    [HttpPatch("{commentId}")]
    public async Task<ActionResult<CommentResponseDto>> ChangeCommentAsync(
        Guid projectId, Guid ticketId, Guid commentId, ChangeCommentDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _commentService.ChangeCommentAsync(
            projectId, ticketId, commentId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return _commentService.ToErrorResult(this, error);
    }

    [HttpDelete("{commentId}")]
    public async Task<IActionResult> DeleteCommentAsync(
        Guid projectId, Guid ticketId, Guid commentId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var error = await _commentService.DeleteCommentAsync(
            projectId, ticketId, commentId, userId, User.IsInRole("Admin"));

        if (error == null)
        {
            return Ok();
        }

        return _commentService.ToErrorResult(this, error);
    }
}
