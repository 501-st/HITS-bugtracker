using BugTracker.Domain.Memberships;
using BugTracker.Domain.Projects;
using BugTracker.Domain.Users;
using BugTracker.Domain.Software;
using BugTracker.Domain.Tickets;
using BugTracker.Domain.Comments;
using BugTracker.Domain.FixPlans;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Persistence.Data;

public class BugTrackerDbContext
    : IdentityDbContext<User>
{
    public BugTrackerDbContext(
        DbContextOptions<BugTrackerDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<Software> Software => Set<Software>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<FixPlan> FixPlans => Set<FixPlan>();

    public DbSet<FixPlanItem> FixPlanItems => Set<FixPlanItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var membership = builder.Entity<Membership>();

        membership.HasKey(member => new { member.ProjectId, member.UserId });

        membership.Property(member => member.Role)
            .HasConversion<string>()
            .HasMaxLength(10);

        membership.HasOne<Project>()
            .WithMany()
            .HasForeignKey(member => member.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        membership.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        var software = builder.Entity<Software>();

        software.Property(item => item.Name)
            .HasMaxLength(100);

        software.HasOne<Project>()
            .WithMany()
            .HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        var ticket = builder.Entity<Ticket>();

        ticket.Property(item => item.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        ticket.Property(item => item.MergeRequestUrl)
            .HasMaxLength(2048);

        ticket.Property(item => item.ReleaseVersion)
            .HasMaxLength(100);

        ticket.Property(item => item.AttachmentName)
            .HasMaxLength(255);

        ticket.HasOne<Project>()
            .WithMany()
            .HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        ticket.HasOne<Software>()
            .WithMany()
            .HasForeignKey(item => item.SoftwareId)
            .OnDelete(DeleteBehavior.Cascade);

        ticket.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.AuthorId)
            .OnDelete(DeleteBehavior.SetNull);

        ticket.HasOne(item => item.Assignee)
            .WithMany()
            .HasForeignKey(item => item.AssigneeId)
            .OnDelete(DeleteBehavior.SetNull);

        var attachment = builder.Entity<TicketAttachment>();

        attachment.HasKey(item => item.TicketId);

        attachment.HasOne<Ticket>()
            .WithOne()
            .HasForeignKey<TicketAttachment>(item => item.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        var comment = builder.Entity<Comment>();

        comment.Property(item => item.Text)
            .HasMaxLength(5000);

        comment.Property(item => item.AuthorFullName)
            .HasMaxLength(200);

        comment.HasOne<Ticket>()
            .WithMany()
            .HasForeignKey(item => item.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        comment.HasOne(item => item.Author)
            .WithMany()
            .HasForeignKey(item => item.AuthorId)
            .OnDelete(DeleteBehavior.SetNull);

        var fixPlan = builder.Entity<FixPlan>();

        fixPlan.HasKey(plan => plan.ProjectId);

        fixPlan.HasOne<Project>()
            .WithOne()
            .HasForeignKey<FixPlan>(plan => plan.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        var fixPlanItem = builder.Entity<FixPlanItem>();

        fixPlanItem.HasKey(item => item.TicketId);

        fixPlanItem.Property(item => item.Reason)
            .HasMaxLength(1000);

        fixPlanItem.HasOne<FixPlan>()
            .WithMany(plan => plan.Items)
            .HasForeignKey(item => item.FixPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        fixPlanItem.HasOne(item => item.Ticket)
            .WithOne()
            .HasForeignKey<FixPlanItem>(item => item.TicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
