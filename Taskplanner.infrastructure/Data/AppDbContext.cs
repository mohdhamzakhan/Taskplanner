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

            e.HasMany(t => t.Delegations).WithOne(d => d.Task).HasForeignKey(d => d.TaskId);
            e.HasMany(t => t.Alerts).WithOne(a => a.Task).HasForeignKey(a => a.TaskId);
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
    }
}