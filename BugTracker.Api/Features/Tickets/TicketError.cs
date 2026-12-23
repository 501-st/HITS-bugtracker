namespace BugTracker.Api.Features.Tickets;

public enum TicketError
{
    ProjectNotFound,
    SoftwareNotFound,
    TicketNotFound,
    UserNotFound,
    InvalidAssignee,
    InvalidStatusTransition,
    FixResultRequired,
    Forbidden,
    InvalidDeadlineRange,
    DeadlineInPast,
    AttachmentNotFound,
    AttachmentTooLarge,
    InvalidAttachment
}
