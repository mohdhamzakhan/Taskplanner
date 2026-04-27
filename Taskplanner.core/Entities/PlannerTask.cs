using System.ComponentModel.DataAnnotations.Schema;
using Taskplanner.core.Enums;

namespace Taskplanner.Core.Entities;

[Table("TP_PLANNERTASK")]
public class PlannerTask
{
    public Guid TaskId { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Deadline { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public core.Enums.TaskStatus Status { get; set; } = core.Enums.TaskStatus.Pending;

    // Creator
    public string CreatedByLdapUid { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;

    // Current assignee (original assignment - AD/LDAP)
    public string? AssigneeLdapUid { get; set; }
    public string? AssigneeName { get; set; }

    // If "Others" selected
    public string? AssigneeOtherName { get; set; }

    public bool IsOtherAssignee { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // Navigation
    public ICollection<TaskDelegation> Delegations { get; set; } = new List<TaskDelegation>();
    public ICollection<TaskAlert> Alerts { get; set; } = new List<TaskAlert>();
}

[Table("TP_TASKDELEGATION")]
public class TaskDelegation
{
    public Guid DelegationId { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public PlannerTask Task { get; set; } = null!;

    public string FromLdapUid { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;

    public string? ToLdapUid { get; set; }
    public string? ToName { get; set; }
    public string? ToOtherName { get; set; }
    public bool IsOtherAssignee { get; set; } = false;

    public int ChainLevel { get; set; } = 1;
    public DateTime DelegatedAt { get; set; } = DateTime.Now;
    public string? Notes { get; set; }
}

[Table("TP_TASKALERT")]
public class TaskAlert
{
    public Guid AlertId { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public PlannerTask Task { get; set; } = null!;
    public string AlertType { get; set; } = string.Empty; // DueSoon, Overdue, DueToday
    public string SentToLdapUid { get; set; } = string.Empty;
    public string SentToEmail { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.Now;
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}

public class LdapUser
{
    public string Uid { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Department { get; set; }
    public string? Title { get; set; }
}