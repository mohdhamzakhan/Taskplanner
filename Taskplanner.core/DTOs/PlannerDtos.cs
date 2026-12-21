using Taskplanner.core.Enums;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.Core.DTOs;

// ── Task DTOs ──────────────────────────────────────────────

public class CreateTaskDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Now;
    public DateTime? FollowUpDate { get; set; }
    public DateTime Deadline { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string? Department { get; set; }
    public string? Category { get; set; }
    public string? AssigneeLdapUid { get; set; }
    public string? AssigneeName { get; set; }
    public bool IsOtherAssignee { get; set; } = false;
    public string? AssigneeOtherName { get; set; }
    public List<string> WatcherUids { get; set; } = new();
}

public class UpdateTaskDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime? Deadline { get; set; }
    public TaskPriority? Priority { get; set; }
    public TaskStatus? Status { get; set; }
    public string? StatusComment { get; set; }  // comment attached to status change
    public string? Department { get; set; }
    public string? Category { get; set; }

    public string? AssigneeLdapUid { get; set; }
    public string? AssigneeName { get; set; }
    public bool? IsOtherAssignee { get; set; }
    public string? AssigneeOtherName { get; set; }
}


public class TaskDto
{
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime Deadline { get; set; }
    public TaskPriority Priority { get; set; }
    public string PriorityLabel => Priority.ToString();
    public TaskStatus Status { get; set; }
    public string StatusLabel => Status.ToString();
    public string? Department { get; set; }
    public string? Category { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public string CreatedByLdapUid { get; set; } = string.Empty;
    public string? AssigneeLdapUid { get; set; }
    public string? AssigneeName { get; set; }
    public bool IsOtherAssignee { get; set; }
    public string? AssigneeOtherName { get; set; }
    public string DisplayAssigneeName => IsOtherAssignee ? (AssigneeOtherName ?? "Unknown") : (AssigneeName ?? "Unassigned");
    public bool IsAiGenerated { get; set; }
    public string? ChromaDocumentId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsOverdue => Deadline < DateTime.Now && Status != TaskStatus.Completed && Status != TaskStatus.Cancelled;
    public bool IsDueThisWeek
    {
        get
        {
            var now = DateTime.Now;
            var endOfWeek = now.AddDays(7 - (int)now.DayOfWeek);
            return Deadline >= now && Deadline <= endOfWeek;
        }
    }
    public List<DelegationStepDto> DelegationChain { get; set; } = new();
    public List<TaskCommentDto> Comments { get; set; } = new();
    public List<TaskWatcherDto> Watchers { get; set; } = new();
    public Guid? ParentTaskId { get; set; }
}

public class TaskListDto
{
    public List<TaskDto> Tasks { get; set; } = new();
    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public int OverdueCount { get; set; }
    public int DueThisWeekCount { get; set; }
    public int CompletedThisMonthCount { get; set; }
    public int InProgressCount { get; set; }
}

// ── Comment DTOs ───────────────────────────────────────────

public class AddCommentDto
{
    public string Content { get; set; } = string.Empty;
    public string? NewStatus { get; set; }  // optional — set if this is a status update
}

public class TaskCommentDto
{
    public Guid CommentId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorLdapUid { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsStatusUpdate { get; set; }
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class TaskWatcherDto
{
    public string LdapUid { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

// ── Delegation DTOs ────────────────────────────────────────

public class DelegateTaskDto
{
    public string? ToLdapUid { get; set; }
    public string? ToName { get; set; }
    public bool IsOtherAssignee { get; set; } = false;
    public string? ToOtherName { get; set; }
    public string? Notes { get; set; }
}

public class DelegationStepDto
{
    public string FromName { get; set; } = string.Empty;
    public string? ToName { get; set; }
    public string? ToOtherName { get; set; }
    public bool IsOtherAssignee { get; set; }
    public string DisplayToName => IsOtherAssignee ? (ToOtherName ?? "") : (ToName ?? "");
    public int ChainLevel { get; set; }
    public DateTime DelegatedAt { get; set; }
    public string? Notes { get; set; }
}

// ── Filter DTOs ────────────────────────────────────────────

public class TaskFilterDto
{
    public string? AssigneeLdapUid { get; set; }
    public TaskPriority? Priority { get; set; }
    public TaskStatus? Status { get; set; }
    public string? Department { get; set; }
    public DateTime? DeadlineFrom { get; set; }
    public DateTime? DeadlineTo { get; set; }
    public string? DatePreset { get; set; }
    public string? SearchText { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? View { get; set; }
    public bool? IsOverdue { get; set; }
    public bool? ExcludeCompleted { get; set; }
    public bool? ExcludeOverdue { get; set; }
}

// ── Dashboard / Chart DTOs ─────────────────────────────────

public class DashboardStatsDto
{
    public int TotalPending { get; set; }
    public int TotalOverdue { get; set; }
    public int DueThisWeek { get; set; }
    public int DueNextWeek { get; set; }
    public int CompletedThisMonth { get; set; }
    public int TotalTasks { get; set; }
    public int InProgress { get; set; }
    public List<PriorityCountDto> ByPriority { get; set; } = new();
    public List<StatusCountDto> ByStatus { get; set; } = new();
    public List<WeeklyCompletionDto> WeeklyCompletion { get; set; } = new();
    public List<AssigneeWorkloadDto> AssigneeWorkload { get; set; } = new();
    public List<DepartmentCountDto> ByDepartment { get; set; } = new();
}


public class PriorityCountDto { public string Priority { get; set; } = ""; public int Count { get; set; } }
public class StatusCountDto { public string Status { get; set; } = ""; public int Count { get; set; } }
public class DepartmentCountDto { public string Department { get; set; } = ""; public int Count { get; set; } }

public class WeeklyCompletionDto
{
    public string Week { get; set; } = string.Empty;
    public int Completed { get; set; }
    public int Created { get; set; }
}

public class AssigneeWorkloadDto
{
    public string AssigneeName { get; set; } = string.Empty;
    public int PendingTasks { get; set; }
    public int OverdueTasks { get; set; }
}

// ── ChromaDB / AI DTOs ────────────────────────────────────

public class RegisterChromaCollectionDto
{
    public string CollectionId { get; set; } = string.Empty;
    public string CollectionName { get; set; } = string.Empty;
    public string? UserEmailHash { get; set; }
}

public class AiTaskSuggestionDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SuggestedPriority { get; set; } = "Medium";
    public string? SuggestedDepartment { get; set; }
    public string SourceDocumentId { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
    public bool AlreadyExists { get; set; } = false;
}

public class ChromaCollectionDto
{
    public Guid Id { get; set; }
    public string CollectionId { get; set; } = string.Empty;
    public string CollectionName { get; set; } = string.Empty;
    public DateTime? LastSyncedAt { get; set; }
}

// ── LDAP / User DTOs ──────────────────────────────────────

public class LdapUserDto
{
    public string Uid { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Department { get; set; }
    public string? Title { get; set; }
}

public class LoginRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string Uid { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime ExpiresAt { get; set; }
}
public class AddWatcherDto
{
    public string LdapUid { get; set; } = "";
    public string DisplayName { get; set; } = "";
}