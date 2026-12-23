using System.Linq.Expressions;
using BugTracker.Api.Features.Memberships;
using BugTracker.Api.Features.Tickets.Dto;
using BugTracker.Domain.Memberships;
using BugTracker.Domain.Tickets;
using BugTracker.Domain.Users;
using BugTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Features.Tickets;

public class TicketService
{
    private readonly BugTrackerDbContext _dbContext;
    private readonly MembershipService _membershipService;

    public TicketService(
        BugTrackerDbContext dbContext,
        MembershipService membershipService)
    {
        _dbContext = dbContext;
        _membershipService = membershipService;
    }

    public async Task<(List<TicketResponseDto>? Tickets, TicketError? Error)> GetAllTicketsAsync(
        Guid projectId, string userId, bool isAdmin, TicketFilterDto filter)
    {
        var isInvalidDeadlineRange = filter.DeadlineFrom > filter.DeadlineTo;

        if (isInvalidDeadlineRange)
        {
            return (null, TicketError.InvalidDeadlineRange);
        }

        var error = await CheckProjectAccessAsync(projectId, userId, isAdmin, false);

        if (error != null)
        {
            return (null, error);
        }

        var query = _dbContext.Tickets
            .AsNoTracking()
            .Include(ticket => ticket.Assignee)
            .Where(ticket => ticket.ProjectId == projectId);

        void AddFilter(bool enabled, Expression<Func<Ticket, bool>> predicate)
        {
            if (enabled)
            {
                query = query.Where(predicate);
            }
        }

        AddFilter(filter.SoftwareId != null, ticket => ticket.SoftwareId == filter.SoftwareId);
        AddFilter(filter.Status != null, ticket => ticket.Status == filter.Status);
        AddFilter(filter.Priority != null, ticket => ticket.Priority == filter.Priority);
        AddFilter(!string.IsNullOrWhiteSpace(filter.AssigneeId), ticket => ticket.AssigneeId == filter.AssigneeId);
        AddFilter(filter.DeadlineFrom != null, ticket => ticket.Deadline >= filter.DeadlineFrom);
        AddFilter(filter.DeadlineTo != null, ticket => ticket.Deadline <= filter.DeadlineTo);

        var tickets = await query.ToListAsync();
        return (tickets.Select(new TicketListResponseForwarder().Project).ToList(), null);
    }

    public async Task<(TicketResponseDto? Ticket, TicketError? Error)> GetTicketAsync(
        Guid projectId, Guid ticketId, string userId, bool isAdmin)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, isAdmin, false);

        if (error != null)
        {
            return (null, error);
        }

        var ticket = await _dbContext.Tickets
            .AsNoTracking()
            .Include(ticket => ticket.Assignee)
            .FirstOrDefaultAsync(ticket =>
               ticket.ProjectId == projectId && ticket.Id == ticketId);

        if (ticket == null)
        {
            return (null, TicketError.TicketNotFound);
        }

        return (TicketMapping.ToResponseDto(ticket), null);
    }

    public async Task<((string Name, byte[] Content)? File, TicketError? Error)> GetAttachmentAsync(
        Guid projectId, Guid ticketId, string userId, bool isAdmin)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, isAdmin, false);

        if (error != null)
        {
            return (null, error);
        }

        var attachment = await _dbContext.Tickets
            .Where(ticket =>
                ticket.ProjectId == projectId && ticket.Id == ticketId && ticket.AttachmentName != null)
            .Join(_dbContext.TicketAttachments,
                ticket => ticket.Id,
                file => file.TicketId,
                (ticket, file) => new { Name = ticket.AttachmentName!, file.Content })
            .FirstOrDefaultAsync();

        return attachment == null
            ? (null, TicketError.AttachmentNotFound)
            : ((attachment.Name, attachment.Content), null);
    }

    public async Task<(TicketResponseDto? Ticket, TicketError? Error)> CreateTicketAsync(
        Guid projectId, string userId, CreateTicketDto dto, IFormFile? attachment = null)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, false, true);

        if (error != null)
        {
            return (null, error);
        }

        var softwareExists = await SoftwareExistsInProjectAsync(projectId, dto.SoftwareId);

        if (!softwareExists)
        {
            return (null, TicketError.SoftwareNotFound);
        }

        var authorFullName = await _dbContext.Users
            .Where(user => user.Id == userId)
            .Select(user => user.FullName)
            .FirstOrDefaultAsync();

        if (authorFullName == null)
        {
            return (null, TicketError.UserNotFound);
        }

        var ticket = new Ticket
        {
            ProjectId = projectId,
            SoftwareId = dto.SoftwareId,
            AuthorId = userId,
            AuthorFullName = authorFullName,
            Description = dto.Description.Trim(),
            Steps = dto.Steps.Trim(),
        };

        if (attachment != null)
        {
            var attachmentError = await ChangeAttachmentAsync(ticket, attachment, false, isNewTicket: true);

            if (attachmentError != null)
            {
                return (null, attachmentError);
            }
        }

        _dbContext.Tickets.Add(ticket);
        await _dbContext.SaveChangesAsync();

        return (TicketMapping.ToResponseDto(ticket), null);
    }

    public async Task<(TicketResponseDto? Ticket, TicketError? Error)> ChangeTicketDetailsAsync(
        Guid projectId, Guid ticketId, string userId, ChangeTicketDetailsDto dto,
        IFormFile? attachment = null, bool removeAttachment = false)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(
            project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, TicketError.ProjectNotFound);
        }

        var hasTesterPermissions = await _membershipService.HasTesterPermissionsAsync(projectId, userId);

        if (!hasTesterPermissions)
        {
            return (null, TicketError.Forbidden);
        }

        var ticket = await _dbContext.Tickets
            .Include(item => item.Assignee)
            .FirstOrDefaultAsync(item =>
                item.ProjectId == projectId && item.Id == ticketId);

        if (ticket == null)
        {
            return (null, TicketError.TicketNotFound);
        }

        var softwareId = dto.SoftwareId;

        if (softwareId != null)
        {
            var softwareExists = await SoftwareExistsInProjectAsync(projectId, softwareId.Value);

            if (!softwareExists)
            {
                return (null, TicketError.SoftwareNotFound);
            }

            ticket.SoftwareId = softwareId.Value;
        }

        if (dto.Description != null)
        {
            ticket.Description = dto.Description.Trim();
        }

        if (dto.Steps != null)
        {
            ticket.Steps = dto.Steps.Trim();
        }

        if (attachment != null || removeAttachment)
        {
            var attachmentError = await ChangeAttachmentAsync(ticket, attachment, removeAttachment);

            if (attachmentError != null)
            {
                return (null, attachmentError);
            }
        }

        await _dbContext.SaveChangesAsync();

        return (TicketMapping.ToResponseDto(ticket), null);
    }

    private async Task<TicketError?> ChangeAttachmentAsync(
        Ticket ticket, IFormFile? upload, bool removeAttachment, bool isNewTicket = false)
    {
        var isUploadTooLarge = upload?.Length > TicketAttachmentFile.MaxBytes;

        if (isUploadTooLarge)
        {
            return TicketError.AttachmentTooLarge;
        }

        var hasNoUpload = upload == null;

        if (hasNoUpload)
        {
            var attachmentToRemove = isNewTicket
                ? null
                : await _dbContext.TicketAttachments.FirstOrDefaultAsync(file => file.TicketId == ticket.Id);
            var hasAttachmentToRemove = attachmentToRemove != null;

            if (hasAttachmentToRemove)
            {
                _dbContext.TicketAttachments.Remove(attachmentToRemove!);
            }

            ticket.AttachmentName = null;
            return null;
        }

        var file = upload!;
        var name = Path.GetFileName(file.FileName.Replace('\\', '/')).Trim();
        var contentType = TicketAttachmentFile.GetContentType(name);
        var isInvalidUpload = removeAttachment || file.Length == 0 || name.Length > 255 ||
            name.Any(char.IsControl) || contentType == null;

        if (isInvalidUpload)
        {
            return TicketError.InvalidAttachment;
        }

        byte[] content;
        using (var stream = new MemoryStream((int)file.Length))
        {
            await file.CopyToAsync(stream);
            content = stream.ToArray();
        }

        var hasMismatchedContentType = !TicketAttachmentFile.MatchesContentType(contentType!, content);

        if (hasMismatchedContentType)
        {
            return TicketError.InvalidAttachment;
        }

        if (isNewTicket)
        {
            _dbContext.TicketAttachments.Add(new TicketAttachment { TicketId = ticket.Id, Content = content });
            ticket.AttachmentName = name;
            return null;
        }

        var current = await _dbContext.TicketAttachments
            .FirstOrDefaultAsync(file => file.TicketId == ticket.Id);
        var hasNoCurrentAttachment = current == null;

        if (hasNoCurrentAttachment)
        {
            _dbContext.TicketAttachments.Add(new TicketAttachment { TicketId = ticket.Id, Content = content });
        }
        else
        {
            current!.Content = content;
        }

        ticket.AttachmentName = name;
        return null;
    }

    public async Task<(TicketResponseDto? Ticket, TicketError? Error)> ManageTicketAsync(
        Guid projectId, Guid ticketId, string userId, ChangeTicketDto dto)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return (null, TicketError.ProjectNotFound);
        }

        var hasTeamLeadPermissions = await _membershipService.HasTeamLeadPermissionsAsync(projectId, userId);

        if (!hasTeamLeadPermissions)
        {
            return (null, TicketError.Forbidden);
        }

        var ticket = await _dbContext.Tickets
            .FirstOrDefaultAsync(ticket =>
                ticket.ProjectId == projectId && ticket.Id == ticketId);

        if (ticket == null)
        {
            return (null, TicketError.TicketNotFound);
        }

        if (dto.Deadline < new TicketDeadlineClock().Today())
        {
            return (null, TicketError.DeadlineInPast);
        }

        User? assignee = null;

        if (dto.AssigneeId != null)
        {
            assignee = await _dbContext.Users
                .FirstOrDefaultAsync(user =>
                    user.Id == dto.AssigneeId &&
                    _dbContext.Memberships.Any(member =>
                        member.ProjectId == projectId &&
                        member.UserId == user.Id &&
                        (member.Role == ProjectRole.Developer || member.Role == ProjectRole.TeamLead)));

            if (assignee == null)
            {
                return (null, TicketError.InvalidAssignee);
            }
        }

        TicketMapping.WritePlanningFields(ticket, dto.AssigneeId, assignee, dto.Priority, dto.Deadline);
        await _dbContext.SaveChangesAsync();

        return (TicketMapping.ToResponseDto(ticket), null);
    }

    public async Task<(TicketResponseDto? Ticket, TicketError? Error)> ChangeTicketStatusAsync(
        Guid projectId, Guid ticketId, string userId, ChangeTicketStatusDto dto)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, false, false);

        if (error != null)
        {
            return (null, error);
        }

        var ticket = await _dbContext.Tickets
            .Include(item => item.Assignee)
            .FirstOrDefaultAsync(item =>
                item.ProjectId == projectId && item.Id == ticketId);

        if (ticket == null)
        {
            return (null, TicketError.TicketNotFound);
        }

        if (!CanChangeStatus((int)ticket.Status, (int)dto.Status))
        {
            return (null, TicketError.InvalidStatusTransition);
        }

        var isStatusChangeForbidden = !await HasStatusChangePermissionsAsync(
            projectId, userId, ticket.AssigneeId, dto.Status);

        if (isStatusChangeForbidden)
        {
            return (null, TicketError.Forbidden);
        }

        var update = new StatusUpdate(dto.Status);
        if (update.Status == TicketStatus.Fixed)
        {
            if (string.IsNullOrWhiteSpace(dto.MergeRequestUrl) ||
                string.IsNullOrWhiteSpace(dto.ReleaseVersion))
            {
                return (null, TicketError.FixResultRequired);
            }

            update.StageFixResult(dto.MergeRequestUrl, dto.ReleaseVersion);
        }

        if (update.ReadFixResult() is { } fixResult)
        {
            ticket.MergeRequestUrl = fixResult.MergeRequestUrl.Trim();
            ticket.ReleaseVersion = fixResult.ReleaseVersion.Trim();
        }

        ticket.Status = update.Status;
        await _dbContext.SaveChangesAsync();

        return (TicketMapping.ToResponseDto(ticket), null);
    }

    private async Task<bool> HasStatusChangePermissionsAsync(
        Guid projectId, string userId, string? assigneeId, TicketStatus nextStatus)
    {
        var requiresDeveloperPermissions = nextStatus == TicketStatus.InProgress || nextStatus == TicketStatus.Fixed;

        if (requiresDeveloperPermissions)
        {
            var hasDeveloperPermissions = await _membershipService.HasDeveloperPermissionsAsync(projectId, userId);
            return hasDeveloperPermissions && assigneeId == userId;
        }

        return await _membershipService.HasTesterPermissionsAsync(projectId, userId);
    }

    private static bool CanChangeStatus(int currentStatus, int nextStatus)
    {
        var isDeveloperStatus = nextStatus == (int)TicketStatus.InProgress || nextStatus == (int)TicketStatus.Fixed;
        var isTesterStatus = nextStatus == (int)TicketStatus.OnReview || nextStatus == (int)TicketStatus.NeedsRework ||
            nextStatus == (int)TicketStatus.Closed;

        if (isDeveloperStatus)
        {
            switch ((TicketStatus)currentStatus)
            {
                case TicketStatus.New:
                case TicketStatus.InProgress:
                case TicketStatus.Fixed:
                case TicketStatus.NeedsRework:
                    return true;
                default:
                    return false;
            }
        }
        else if (isTesterStatus)
        {
            switch ((TicketStatus)currentStatus)
            {
                case TicketStatus.Fixed:
                case TicketStatus.OnReview:
                case TicketStatus.NeedsRework:
                case TicketStatus.Closed:
                    return true;
                default:
                    return false;
            }
        }
        else
        {
            return false;
        }
    }

    private sealed class StatusUpdate(TicketStatus status)
    {
        private (string MergeRequestUrl, string ReleaseVersion)? _fixResult;

        internal TicketStatus Status { get; } = status;

        internal void StageFixResult(string mergeRequestUrl, string releaseVersion)
            => _fixResult = (mergeRequestUrl, releaseVersion);

        internal (string MergeRequestUrl, string ReleaseVersion)? ReadFixResult() => _fixResult;
    }

    private sealed class TicketDeadlineClock
    {
        internal DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);
    }

    private sealed class TicketListResponseForwarder
    {
        internal TicketResponseDto Project(Ticket ticket) => TicketMapping.ToResponseDto(ticket);
    }

    private Task<bool> SoftwareExistsInProjectAsync(Guid projectId, Guid softwareId)
    {
        return _dbContext.Software.AnyAsync(software =>
            software.Id == softwareId && software.ProjectId == projectId);
    }

    private async Task<TicketError?> CheckProjectAccessAsync(
        Guid projectId, string userId, bool isAdmin, bool requireTesterPermissions)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);

        if (!projectExists)
        {
            return TicketError.ProjectNotFound;
        }

        if (requireTesterPermissions)
        {
            var hasTesterPermissions = await _membershipService.HasTesterPermissionsAsync(projectId, userId);

            if (!hasTesterPermissions)
            {
                return TicketError.Forbidden;
            }
        }
        else if (!isAdmin)
        {
            var isMember = await _membershipService.IsMemberAsync(projectId, userId);

            if (!isMember)
            {
                return TicketError.Forbidden;
            }
        }

        return null;
    }
}
