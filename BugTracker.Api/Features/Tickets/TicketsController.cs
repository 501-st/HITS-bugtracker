using BugTracker.Api.Features.Tickets.Dto;
using BugTracker.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace BugTracker.Api.Features.Tickets;

[ApiController]
[Authorize]
[Route("api/projects/{projectId}/tickets")]
public class TicketsController : ControllerBase
{
    private readonly TicketService _ticketService;
    private readonly UserManager<User> _userManager;

    public TicketsController(
        TicketService ticketService,
        UserManager<User> userManager)
    {
        _ticketService = ticketService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<TicketResponseDto>>> GetAllTicketsAsync(
        Guid projectId, [FromQuery] TicketFilterDto filter)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.GetAllTicketsAsync(
            projectId, userId, User.IsInRole("Admin"), filter);

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    [HttpGet("{ticketId}")]
    public async Task<ActionResult<TicketResponseDto>> GetTicketAsync(
        Guid projectId, Guid ticketId)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.GetTicketAsync(
            projectId, ticketId, userId, User.IsInRole("Admin"));

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TicketAttachmentFile.MaxBytes + 64 * 1024)]
    [ProducesResponseType(typeof(TicketResponseDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TicketResponseDto>> CreateTicketAsync(
        Guid projectId, [FromForm] CreateTicketDto dto, IFormFile? attachment)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.CreateTicketAsync(projectId, userId, dto, attachment);

        if (result != null)
        {
            return Created($"/api/projects/{projectId}/tickets/{result.Id}", result);
        }

        return ToErrorResult(error);
    }

    [HttpPatch("{ticketId}")]
    public async Task<ActionResult<TicketResponseDto>> ManageTicketAsync(
        Guid projectId, Guid ticketId, ChangeTicketDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.ManageTicketAsync(projectId, ticketId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    [HttpPatch("{ticketId}/details")]
    public async Task<ActionResult<TicketResponseDto>> ChangeTicketDetailsAsync(
        Guid projectId, Guid ticketId, ChangeTicketDetailsDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.ChangeTicketDetailsAsync(
            projectId, ticketId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    [HttpPatch("{ticketId}/details-with-attachment")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TicketAttachmentFile.MaxBytes + 64 * 1024)]
    public async Task<ActionResult<TicketResponseDto>> ChangeTicketAttachmentAsync(
        Guid projectId, Guid ticketId, [FromForm] ChangeTicketAttachmentDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.ChangeTicketDetailsAsync(
            projectId, ticketId, userId, dto, dto.Attachment, dto.RemoveAttachment);

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    [HttpGet("{ticketId}/attachment")]
    public async Task<IActionResult> GetAttachmentAsync(
        Guid projectId, Guid ticketId, [FromQuery] bool download)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.GetAttachmentAsync(
            projectId, ticketId, userId, User.IsInRole("Admin"));

        if (result is not { } attachment)
        {
            return ToErrorResult(error);
        }

        var contentType = TicketAttachmentFile.GetContentType(attachment.Name);
        if (contentType == null)
        {
            return ToErrorResult(TicketError.AttachmentNotFound);
        }

        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src data:";

        if (download)
        {
            return File(attachment.Content, contentType, attachment.Name);
        }

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(attachment.Name);
        Response.GetTypedHeaders().ContentDisposition = disposition;
        return File(attachment.Content, contentType);
    }

    [HttpPatch("{ticketId}/status")]
    public async Task<ActionResult<TicketResponseDto>> ChangeTicketStatusAsync(
        Guid projectId, Guid ticketId, ChangeTicketStatusDto dto)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
        {
            return Unauthorized();
        }

        var (result, error) = await _ticketService.ChangeTicketStatusAsync(
            projectId, ticketId, userId, dto);

        if (result != null)
        {
            return Ok(result);
        }

        return ToErrorResult(error);
    }

    private ActionResult ToErrorResult(TicketError? error)
    {
        return error switch
        {
            TicketError.ProjectNotFound => NotFound(new { message = "Project not found" }),
            TicketError.SoftwareNotFound => NotFound(new { message = "Software not found in this project" }),
            TicketError.TicketNotFound => NotFound(new { message = "Ticket not found" }),
            TicketError.UserNotFound => Unauthorized(new { message = "User not found" }),
            TicketError.InvalidAssignee => BadRequest(new
            {
                message = "Assignee must be developer or team lead in this project"
            }),
            TicketError.InvalidStatusTransition => Conflict(new
            {
                message = "This ticket status transition is not allowed"
            }),
            TicketError.FixResultRequired => BadRequest(new
            {
                message = "Merge request URL and release version are required to mark ticket as fixed"
            }),
            TicketError.InvalidDeadlineRange => BadRequest(new
            {
                message = "DeadlineFrom must not be after DeadlineTo"
            }),
            TicketError.DeadlineInPast => BadRequest(new
            {
                message = "Deadline must not be in the past"
            }),
            TicketError.AttachmentNotFound => NotFound(new { message = "Attachment not found" }),
            TicketError.AttachmentTooLarge => StatusCode(StatusCodes.Status413PayloadTooLarge),
            TicketError.InvalidAttachment => BadRequest(new
            {
                code = nameof(TicketError.InvalidAttachment),
                message = "Invalid attachment. Use a PNG, SVG, JPG, or JPEG file."
            }),
            TicketError.Forbidden => Forbid(),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }
}
