using Microsoft.EntityFrameworkCore;
using Taskplanner.core.Enums;
using Taskplanner.Core.Entities;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;


namespace Taskplanner.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<PlannerTask> Tasks => Set<PlannerTask>();
    public DbSet<TaskDelegation> TaskDelegations => Set<TaskDelegation>();
    public DbSet<TaskAlert> TaskAlerts => Set<TaskAlert>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();
    public DbSet<TaskWatcher> TaskWatchers => Set<TaskWatcher>();
    public DbSet<TaskMilestone> TaskMilestones => Set<TaskMilestone>(); 
    public DbSet<RecurringActivity> RecurringActivities => Set<RecurringActivity>();
    public DbSet<UserChromaCollection> UserChromaCollections => Set<UserChromaCollection>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── PlannerTask ──────────────────────────────────
        modelBuilder.Entity<PlannerTask>(e =>
        {
            e.ToTable("TP_PLANNERTASK");
            e.HasKey(t => t.TaskId);
            e.Property(t => t.TaskId)
                .HasColumnName("TASK_ID")
                .HasColumnType("RAW(16)")
                .ValueGeneratedOnAdd();

            e.Property(t => t.Title).HasColumnName("TITLE").HasMaxLength(500).IsRequired();
            e.Property(t => t.Description).HasColumnName("DESCRIPTION").HasColumnType("CLOB");
            e.Property(t => t.Deadline).HasColumnName("DEADLINE").IsRequired();
            e.Property(t => t.StartDate).HasColumnName("START_DATE").IsRequired();
            e.Property(t => t.FollowUpDate).HasColumnName("FOLLOW_UP_DATE");
            e.Property(t => t.Department).HasColumnName("DEPARTMENT").HasMaxLength(100);
            e.Property(t => t.Category).HasColumnName("CATEGORY").HasMaxLength(100);
            e.Property(t => t.Priority)
                .HasColumnName("PRIORITY")
                .HasConversion(p => p.ToString(), s => Enum.Parse<TaskPriority>(s))
                .HasMaxLength(20);
            e.Property(t => t.Status)
                .HasColumnName("STATUS")
                .HasConversion(s => s.ToString(), s => Enum.Parse<TaskStatus>(s))
                .HasMaxLength(20);
            e.Property(t => t.CreatedByLdapUid).HasColumnName("CREATED_BY_UID").HasMaxLength(200);
            e.Property(t => t.CreatedByName).HasColumnName("CREATED_BY_NAME").HasMaxLength(300);
            e.Property(t => t.AssigneeLdapUid).HasColumnName("ASSIGNEE_UID").HasMaxLength(200);
            e.Property(t => t.AssigneeName).HasColumnName("ASSIGNEE_NAME").HasMaxLength(300);
            e.Property(t => t.AssigneeOtherName).HasColumnName("ASSIGNEE_OTHER_NAME").HasMaxLength(300);
            e.Property(t => t.IsOtherAssignee).HasColumnName("IS_OTHER_ASSIGNEE").HasColumnType("NUMBER(1)");
            e.Property(t => t.CreatedAt).HasColumnName("CREATED_AT");
            e.Property(t => t.UpdatedAt).HasColumnName("UPDATED_AT");
            e.Property(t => t.ChromaDocumentId).HasColumnName("CHROMA_DOCUMENT_ID").HasMaxLength(200);
            e.Property(t => t.IsAiGenerated).HasColumnName("IS_AI_GENERATED").HasColumnType("NUMBER(1)");
            e.HasMany(t => t.Delegations).WithOne(d => d.Task).HasForeignKey(d => d.TaskId);
            e.HasMany(t => t.Alerts).WithOne(a => a.Task).HasForeignKey(a => a.TaskId);
            e.Property(t => t.RecurringActivityId).HasColumnName("RECURRING_ACTIVITY_ID").HasColumnType("RAW(16)");
            e.Property(t => t.RecurringDueDate).HasColumnName("RECURRING_DUE_DATE");
            e.Property(t => t.ParentTaskId).HasColumnName("PARENT_TASK_ID").HasColumnType("RAW(16)");
        });

        // ── TaskDelegation ───────────────────────────────
        modelBuilder.Entity<TaskDelegation>(e =>
        {
            e.ToTable("TP_TASKDELEGATION");
            e.HasKey(d => d.DelegationId);
            e.Property(d => d.DelegationId).HasColumnName("DELEGATION_ID").HasColumnType("RAW(16)");
            e.Property(d => d.TaskId).HasColumnName("TASK_ID").HasColumnType("RAW(16)");
            e.Property(d => d.FromLdapUid).HasColumnName("FROM_UID").HasMaxLength(200);
            e.Property(d => d.FromName).HasColumnName("FROM_NAME").HasMaxLength(300);
            e.Property(d => d.ToLdapUid).HasColumnName("TO_UID").HasMaxLength(200);
            e.Property(d => d.ToName).HasColumnName("TO_NAME").HasMaxLength(300);
            e.Property(d => d.ToOtherName).HasColumnName("TO_OTHER_NAME").HasMaxLength(300);
            e.Property(d => d.IsOtherAssignee).HasColumnName("IS_OTHER_ASSIGNEE").HasColumnType("NUMBER(1)");
            e.Property(d => d.ChainLevel).HasColumnName("CHAIN_LEVEL");
            e.Property(d => d.DelegatedAt).HasColumnName("DELEGATED_AT");
            e.Property(d => d.Notes).HasColumnName("NOTES").HasMaxLength(1000);
        });

        // ── TaskAlert ────────────────────────────────────
        modelBuilder.Entity<TaskAlert>(e =>
        {
            e.ToTable("TP_TASKALERT");
            e.HasKey(a => a.AlertId);
            e.Property(a => a.AlertId).HasColumnName("ALERT_ID").HasColumnType("RAW(16)");
            e.Property(a => a.TaskId).HasColumnName("TASK_ID").HasColumnType("RAW(16)");
            e.Property(a => a.AlertType).HasColumnName("ALERT_TYPE").HasMaxLength(50);
            e.Property(a => a.SentToLdapUid).HasColumnName("SENT_TO_UID").HasMaxLength(200);
            e.Property(a => a.SentToEmail).HasColumnName("SENT_TO_EMAIL").HasMaxLength(500);
            e.Property(a => a.SentAt).HasColumnName("SENT_AT");
            e.Property(a => a.IsSuccess).HasColumnName("IS_SUCCESS").HasColumnType("NUMBER(1)");
            e.Property(a => a.ErrorMessage).HasColumnName("ERROR_MESSAGE").HasMaxLength(2000);
        });

        // ── TaskComment ───────────────────────────────────────
        modelBuilder.Entity<TaskComment>(e =>
        {
            e.ToTable("TP_TASKCOMMENT");
            e.HasKey(c => c.CommentId);
            e.Property(c => c.CommentId).HasColumnName("COMMENT_ID").HasColumnType("RAW(16)");
            e.Property(c => c.TaskId).HasColumnName("TASK_ID").HasColumnType("RAW(16)");
            e.Property(c => c.AuthorLdapUid).HasColumnName("AUTHOR_UID").HasMaxLength(200);
            e.Property(c => c.AuthorName).HasColumnName("AUTHOR_NAME").HasMaxLength(300);
            e.Property(c => c.Content).HasColumnName("CONTENT").HasColumnType("CLOB");
            e.Property(c => c.IsStatusUpdate).HasColumnName("IS_STATUS_UPDATE").HasColumnType("NUMBER(1)");
            e.Property(c => c.PreviousStatus).HasColumnName("PREV_STATUS").HasMaxLength(50);
            e.Property(c => c.NewStatus).HasColumnName("NEW_STATUS").HasMaxLength(50);
            e.Property(c => c.CreatedAt).HasColumnName("CREATED_AT");
        });

        // ── TaskWatcher ───────────────────────────────────────
        modelBuilder.Entity<TaskWatcher>(e =>
        {
            e.ToTable("TP_TASKWATCHER");
            e.HasKey(w => w.WatcherId);
            e.Property(w => w.WatcherId).HasColumnName("WATCHER_ID").HasColumnType("RAW(16)");
            e.Property(w => w.TaskId).HasColumnName("TASK_ID").HasColumnType("RAW(16)");
            e.Property(w => w.LdapUid).HasColumnName("LDAP_UID").HasMaxLength(200);
            e.Property(w => w.DisplayName).HasColumnName("DISPLAY_NAME").HasMaxLength(300);
            e.Property(w => w.AddedAt).HasColumnName("ADDED_AT");
            e.HasIndex(w => new { w.TaskId, w.LdapUid }).IsUnique();
        });

        // ── UserChromaCollection ──────────────────────────────
        modelBuilder.Entity<UserChromaCollection>(e =>
        {
            e.ToTable("TP_USERCHROMACOLLECTIONS");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("ID").HasColumnType("RAW(16)");
            e.Property(c => c.LdapUid).HasColumnName("LDAP_UID").HasMaxLength(200);
            e.Property(c => c.CollectionId).HasColumnName("COLLECTION_ID").HasMaxLength(200);
            e.Property(c => c.CollectionName).HasColumnName("COLLECTION_NAME").HasMaxLength(300);
            e.Property(c => c.UserEmailHash).HasColumnName("USER_EMAIL_HASH").HasMaxLength(200);
            e.Property(c => c.RegisteredAt).HasColumnName("REGISTERED_AT");
            e.Property(c => c.LastSyncedAt).HasColumnName("LAST_SYNCED_AT");
            e.HasIndex(c => c.LdapUid).IsUnique();
        });

        modelBuilder.Entity<TaskMilestone>(e =>
        {
            e.ToTable("TP_TASKMILESTONE");
            e.HasKey(m => m.MilestoneId);
            e.Property(m => m.MilestoneId).HasColumnName("MILESTONE_ID").HasColumnType("RAW(16)");
            e.Property(m => m.TaskId).HasColumnName("TASK_ID").HasColumnType("RAW(16)");
            e.Property(m => m.Title).HasColumnName("TITLE").HasMaxLength(300);
            e.Property(m => m.TargetDate).HasColumnName("TARGET_DATE");
            e.Property(m => m.Deadline).HasColumnName("DEADLINE");
            e.Property(m => m.Status).HasColumnName("STATUS").HasMaxLength(20).HasDefaultValue("Pending");
            e.Property(m => m.AssigneeLdapUid).HasColumnName("ASSIGNEE_UID").HasMaxLength(200);
            e.Property(m => m.AssigneeName).HasColumnName("ASSIGNEE_NAME").HasMaxLength(300);
            e.Property(m => m.CompletedAt).HasColumnName("COMPLETED_AT");
            e.HasOne<PlannerTask>().WithMany().HasForeignKey(m => m.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(m => m.LinkedTaskId).HasColumnName("LINKED_TASK_ID").HasColumnType("RAW(16)");
        });

        modelBuilder.Entity<RecurringActivity>(e =>
        {
            e.ToTable("TP_RECURRINGACTIVITY");
            e.HasKey(a => a.ActivityId);
            e.Property(a => a.ActivityId).HasColumnName("ACTIVITY_ID").HasColumnType("RAW(16)");
            e.Property(a => a.Title).HasColumnName("TITLE").HasMaxLength(300);
            e.Property(a => a.Frequency).HasColumnName("FREQUENCY").HasMaxLength(20);
            e.Property(a => a.FirstDueDate).HasColumnName("FIRST_DUE_DATE");
            e.Property(a => a.AssigneeLdapUid).HasColumnName("ASSIGNEE_UID").HasMaxLength(200);
            e.Property(a => a.AssigneeName).HasColumnName("ASSIGNEE_NAME").HasMaxLength(300);
            e.Property(a => a.CreatedByLdapUid).HasColumnName("CREATED_BY_UID").HasMaxLength(200);
            e.Property(a => a.CreatedByName).HasColumnName("CREATED_BY_NAME").HasMaxLength(300);
            e.Property(a => a.CreatedAt).HasColumnName("CREATED_AT");
            e.Property(a => a.IsActive).HasColumnName("IS_ACTIVE").HasColumnType("NUMBER(1)");
            e.Property(a => a.Department).HasColumnName("DEPARTMENT").HasMaxLength(100);
            e.Property(a => a.Category).HasColumnName("CATEGORY").HasMaxLength(100);
            e.Property(a => a.FollowUpDaysBefore).HasColumnName("FOLLOW_UP_DAYS_BEFORE");
            e.Property(a => a.Priority).HasColumnName("PRIORITY").HasMaxLength(20).HasDefaultValue("Medium");
            e.Property(a => a.IntervalCount).HasColumnName("INTERVAL_COUNT");
            e.Property(a => a.IntervalUnit).HasColumnName("INTERVAL_UNIT").HasMaxLength(10);
            e.Property(a => a.Months).HasColumnName("MONTHS").HasMaxLength(40);
            e.Property(a => a.Watchers).HasColumnName("WATCHERS").HasMaxLength(2000);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.AuditLogId);
            e.Property(x => x.UserUid).HasMaxLength(100);
            e.Property(x => x.UserName).HasMaxLength(200);
            e.Property(x => x.Action).HasMaxLength(20);
            e.Property(x => x.Path).HasMaxLength(500);
            e.Property(x => x.IpAddress).HasMaxLength(64);
            e.HasIndex(x => new { x.UserUid, x.CreatedAt });
        });

        modelBuilder.Entity<AuditTrail>(e =>
        {
            e.HasKey(x => x.AuditTrailId);
            e.Property(x => x.UserUid).HasMaxLength(100);
            e.Property(x => x.UserName).HasMaxLength(200);
            e.Property(x => x.EntityName).HasMaxLength(100);
            e.Property(x => x.EntityId).HasMaxLength(200);
            e.Property(x => x.TaskId).HasMaxLength(36);
            e.Property(x => x.Operation).HasMaxLength(20);
            e.HasIndex(x => x.TaskId);
        });
    }
}