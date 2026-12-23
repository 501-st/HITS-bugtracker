using BugTracker.Api.Features.FixPlans.Dto;
using BugTracker.Api.Features.Memberships;
using BugTracker.Api.Features.Tickets;
using BugTracker.Domain.FixPlans;
using BugTracker.Domain.Tickets;
using BugTracker.Persistence.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Features.FixPlans;

public class FixPlanService
{
    private readonly BugTrackerDbContext _dbContext;
    private readonly MembershipService _membershipService;

    public FixPlanService(BugTrackerDbContext dbContext, MembershipService membershipService)
    {
        _dbContext = dbContext;
        _membershipService = membershipService;
    }

    public async Task<(FixPlanResponseDto? Plan, FixPlanError? Error)> GetFixPlanAsync(
        Guid projectId, string userId, bool isAdmin)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, isAdmin, false);
        var hasError = error != null;

        if (hasError)
        {
            return (null, error);
        }

        return (await new FixPlanReadForwarder(this).GetAsync(projectId), null);
    }

    public async Task<(FixPlanResponseDto? Plan, FixPlanError? Error)> ChangeFixPlanAsync(
        Guid projectId, string userId, ChangeFixPlanDto dto)
    {
        var error = await CheckProjectAccessAsync(projectId, userId, false, true);
        var hasError = error != null;

        if (hasError)
        {
            return (null, error);
        }

        var ticketIds = dto.Items.Select(item => item.TicketId).ToList();

        var isAnyDuplicates = ticketIds.Distinct().Count() != ticketIds.Count;

        if (isAnyDuplicates)
        {
            return (null, FixPlanError.InvalidTicketSelection);
        }

        var matchingTicketCount = await _dbContext.Tickets.CountAsync(ticket =>
            ticket.ProjectId == projectId && ticketIds.Contains(ticket.Id));
        var hasTicketsOutsideProject = matchingTicketCount != ticketIds.Count;

        if (hasTicketsOutsideProject)
        {
            return (null, FixPlanError.InvalidTicketSelection);
        }

        var fixPlan = await _dbContext.FixPlans
            .Include(p => p.Items)
            .Where(plan => plan.ProjectId == projectId)
            .FirstOrDefaultAsync();

        var currentItems = fixPlan?.Items ?? [];

        foreach (var item in currentItems)
        {
            var shouldRemoveItem = !dto.Items.Any(i => i.TicketId == item.TicketId);

            if (shouldRemoveItem)
            {
                _dbContext.FixPlanItems.Remove(item);
            }
        }

        var currentItemsByTicketId = currentItems.ToDictionary(item => item.TicketId);

        foreach (var selectedItem in dto.Items)
        {
            var selection = new FixPlanSelectionData
            {
                TicketId = selectedItem.TicketId,
                Reason = selectedItem.Reason
            };

            FixPlanItemChange change;
            var item = currentItemsByTicketId.GetValueOrDefault(selection.TicketId);
            var isNewItem = item == null;

            if (isNewItem)
            {
                var newItem = new FixPlanItem
                {
                    FixPlanId = projectId,
                    TicketId = selection.TicketId
                };
                change = new AddFixPlanItem(newItem, selection.Reason);
            }
            else
            {
                change = new EditFixPlanItem(item!, selection.Reason);
            }

            change.Apply(_dbContext);
        }

        await _dbContext.SaveChangesAsync();

        var storedPlan = await _dbContext.FixPlans
            .AsNoTracking()
            .Include(plan => plan.Items)
            .ThenInclude(item => item.Ticket)
            .ThenInclude(ticket => ticket.Assignee)
            .FirstOrDefaultAsync(plan => plan.ProjectId == projectId);

        return (FormatResponse(projectId, storedPlan), null);
    }

    private async Task<FixPlanResponseDto> BuildResponseAsync(Guid projectId)
    {
        var plan = await _dbContext.FixPlans
            .AsNoTracking()
            .Include(plan => plan.Items)
            .ThenInclude(item => item.Ticket)
            .ThenInclude(ticket => ticket.Assignee)
            .FirstOrDefaultAsync(plan => plan.ProjectId == projectId);

        return FormatResponse(projectId, plan);
    }

    private static FixPlanResponseDto FormatResponse(Guid projectId, FixPlan? plan)
    {
        var items = plan?.Items ?? [];
        return new FixPlanResponseDto
        {
            ProjectId = projectId,
            Groups = items
                .GroupBy(item => (int?)item.Ticket.Priority)
                .OrderBy(group => group.Key == null)
                .ThenByDescending(group => group.Key)
                .Select(group => new FixPlanGroupResponseDto
                {
                    Priority = (TicketPriority?)group.Key,
                    Items = group
                        .OrderBy(item => item.Ticket.Deadline == null)
                        .ThenBy(item => item.Ticket.Deadline)
                        .ThenBy(item => item.Ticket.CreatedAt)
                        .Select(FormatItem)
                        .ToList()
                })
                .ToList()
        };
    }

    private async Task<FixPlanError?> CheckProjectAccessAsync(
        Guid projectId, string userId, bool isAdmin, bool requireTeamLeadPermissions)
    {
        var projectExists = await _dbContext.Projects.AnyAsync(project => project.Id == projectId);
        FixPlanError? error;

        if (projectExists)
        {
            if (requireTeamLeadPermissions)
            {
                var hasTeamLeadPermissions = await _membershipService.HasTeamLeadPermissionsAsync(projectId, userId);

                if (hasTeamLeadPermissions)
                {
                    error = null;
                }
                else
                {
                    error = FixPlanError.Forbidden;
                }
            }
            else if (isAdmin)
            {
                error = null;
            }
            else
            {
                var isProjectMember = await _membershipService.IsMemberAsync(projectId, userId);

                if (isProjectMember)
                {
                    error = null;
                }
                else
                {
                    error = FixPlanError.Forbidden;
                }
            }
        }
        else
        {
            error = FixPlanError.ProjectNotFound;
        }

        return error;
    }

    internal ActionResult ToErrorResult(ControllerBase controller, FixPlanError? error)
    {
        return error switch
        {
            FixPlanError.ProjectNotFound => controller.NotFound(new { message = "Project not found" }),
            FixPlanError.InvalidTicketSelection => controller.BadRequest(new
            {
                message = "Select distinct existing tickets from this project"
            }),
            FixPlanError.Forbidden => controller.Forbid(),
            _ => throw new InvalidOperationException($"Unexpected error {error}")
        };
    }

    private static FixPlanItemResponseDto FormatItem(FixPlanItem item)
    {
        var row = new FixPlanItemView(item.Ticket);
        var reason = item.Reason;
        var hasReason = reason != null;

        if (hasReason)
        {
            row.StageReason(reason);
        }

        return row.BuildResponse();
    }

    private sealed class FixPlanItemView(Ticket ticket)
    {
        private string? _reason;

        internal void StageReason(string? reason) => _reason = reason;

        internal FixPlanItemResponseDto BuildResponse() => new()
        {
            Ticket = TicketMapping.ToResponseDto(ticket),
            Reason = _reason
        };
    }

    private sealed class FixPlanSelectionData
    {
        internal Guid TicketId { get; set; }
        internal string? Reason { get; set; }
    }

    private sealed class FixPlanReadForwarder(FixPlanService service)
    {
        internal Task<FixPlanResponseDto> GetAsync(Guid projectId) => service.BuildResponseAsync(projectId);
    }

    private abstract class FixPlanItemChange(FixPlanItem item, string? reason)
    {
        protected abstract FixPlanItemHandler Handler { get; }

        internal void Apply(BugTrackerDbContext dbContext) => Handler.Apply(dbContext, item, reason);
    }

    private sealed class AddFixPlanItem(FixPlanItem item, string? reason) : FixPlanItemChange(item, reason)
    {
        protected override AddFixPlanItemHandler Handler { get; } = new();
    }

    private sealed class EditFixPlanItem(FixPlanItem item, string? reason) : FixPlanItemChange(item, reason)
    {
        protected override EditFixPlanItemHandler Handler { get; } = new();
    }

    private abstract class FixPlanItemHandler
    {
        internal abstract void Apply(BugTrackerDbContext dbContext, FixPlanItem item, string? reason);

        protected static void WriteReason(FixPlanItem item, string? reason)
        {
            item.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        }
    }

    private sealed class AddFixPlanItemHandler : FixPlanItemHandler
    {
        internal override void Apply(BugTrackerDbContext dbContext, FixPlanItem item, string? reason)
        {
            dbContext.FixPlanItems.Add(item);
            WriteReason(item, reason);
        }
    }

    private sealed class EditFixPlanItemHandler : FixPlanItemHandler
    {
        internal override void Apply(BugTrackerDbContext dbContext, FixPlanItem item, string? reason)
        {
            WriteReason(item, reason);
        }
    }
}
