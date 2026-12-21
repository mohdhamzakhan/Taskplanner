using Taskplanner.Core.DTOs;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.Infrastructure.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _repo;
    public TaskService(ITaskRepository repo) => _repo = repo;

    public async Task<TaskDto> CreateTaskAsync(
     CreateTaskDto dto,
     string creatorLdapUid,
     string creatorName)
    {
        var task = new PlannerTask
        {
            Title = dto.Title,
            Description = dto.Description,
            StartDate = dto.StartDate,
            FollowUpDate = dto.FollowUpDate,
            Deadline = dto.Deadline,
            Priority = dto.Priority,
            Status = TaskStatus.Pending,
            Department = dto.Department,
            Category = dto.Category,

            CreatedByLdapUid = creatorLdapUid,
            CreatedByName = creatorName,

            AssigneeLdapUid =
                dto.IsOtherAssignee
                    ? null
                    : dto.AssigneeLdapUid,

            AssigneeName =
                dto.IsOtherAssignee
                    ? null
                    : dto.AssigneeName,

            IsOtherAssignee =
                dto.IsOtherAssignee,

            AssigneeOtherName =
                dto.IsOtherAssignee
                    ? dto.AssigneeOtherName
                    : null
        };

        // ===================================================
        // AUTO ADD CREATOR AS WATCHER
        // ===================================================
        task.Watchers.Add(new TaskWatcher
        {
            TaskId = task.TaskId,
            LdapUid = creatorLdapUid,
            DisplayName = creatorName,
            AddedAt = DateTime.Now
        });

        // ===================================================
        // AUTO ADD ASSIGNEE AS WATCHER
        // ===================================================
        if (!dto.IsOtherAssignee &&
            !string.IsNullOrWhiteSpace(dto.AssigneeLdapUid))
        {
            if (!task.Watchers.Any(x =>
                x.LdapUid == dto.AssigneeLdapUid))
            {
                task.Watchers.Add(new TaskWatcher
                {
                    TaskId = task.TaskId,
                    LdapUid = dto.AssigneeLdapUid!,
                    DisplayName =
                        dto.AssigneeName ??
                        dto.AssigneeLdapUid!,
                    AddedAt = DateTime.Now
                });
            }
        }

        // ===================================================
        // ADD EXTRA WATCHERS FROM UI
        // ===================================================
        foreach (var uid in dto.WatcherUids
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct())
        {
            if (!task.Watchers.Any(x =>
                x.LdapUid == uid))
            {
                task.Watchers.Add(new TaskWatcher
                {
                    TaskId = task.TaskId,
                    LdapUid = uid,
                    DisplayName = uid, // fallback
                    AddedAt = DateTime.Now
                });
            }
        }

        var created =
            await _repo.CreateAsync(task);

        return MapToDto(created);
    }

    private static bool CanChange(PlannerTask t, string uid) =>
    string.Equals(t.CreatedByLdapUid, uid, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(t.AssigneeLdapUid, uid, StringComparison.OrdinalIgnoreCase);

    public async Task<TaskDto?> GetTaskAsync(Guid taskId, string requestingUserUid)
    {
        var task = await _repo.GetByIdAsync(taskId);
        return task == null ? null : MapToDto(task);
    }

    public async Task<TaskListDto> GetTasksAsync(
    TaskFilterDto filter,
    string requestingUserUid)
    {
        var (tasks, total) =
            await _repo.GetFilteredAsync(
                filter,
                requestingUserUid);

        var stats =
            await _repo.GetDashboardStatsAsync(
                requestingUserUid);

        return new TaskListDto
        {
            Tasks = tasks
                .Select(MapToDto)
                .ToList(),

            TotalCount = total,

            PendingCount =
                stats.TotalPending,

            OverdueCount =
                stats.TotalOverdue,

            DueThisWeekCount =
                stats.DueThisWeek,

            CompletedThisMonthCount =
                stats.CompletedThisMonth,

            InProgressCount =
                stats.InProgress
        };
    }

    public async Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto,
        string requestingUserUid, string requestingUserName)
    {
        var task = await _repo.GetByIdAsync(taskId) ?? throw new KeyNotFoundException();

        if (dto.Title != null) task.Title = dto.Title;
        if (dto.Description != null) task.Description = dto.Description;
        if (dto.StartDate.HasValue) task.StartDate = dto.StartDate.Value;
        if (dto.FollowUpDate.HasValue) task.FollowUpDate = dto.FollowUpDate.Value;
        if (dto.Deadline.HasValue) task.Deadline = dto.Deadline.Value;
        if (dto.Priority.HasValue) task.Priority = dto.Priority.Value;
        if (dto.Department != null) task.Department = dto.Department;
        if (dto.Category != null) task.Category = dto.Category;
        if (dto.AssigneeLdapUid != null || dto.IsOtherAssignee.HasValue)
        {
            task.AssigneeLdapUid = dto.IsOtherAssignee == true ? null : dto.AssigneeLdapUid;
            task.AssigneeName = dto.IsOtherAssignee == true ? null : dto.AssigneeName;
            task.IsOtherAssignee = dto.IsOtherAssignee ?? false;
            task.AssigneeOtherName = dto.IsOtherAssignee == true ? dto.AssigneeOtherName : null;
        }
        if (!CanChange(task, requestingUserUid))
            throw new UnauthorizedAccessException("Only the owner or assignee can update this task");

        // Status change — auto-log a comment
        if (dto.Status.HasValue && dto.Status.Value != task.Status)
        {
            var prev = task.Status.ToString();
            task.Status = dto.Status.Value;

            // Auto-mark overdue if past deadline
            if (task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled
                && task.Deadline < DateTime.Now)
                task.Status = TaskStatus.Overdue;

            await _repo.AddCommentAsync(new TaskComment
            {
                TaskId = taskId,
                AuthorLdapUid = requestingUserUid,
                AuthorName = requestingUserName,
                Content = dto.StatusComment ?? $"Status changed to {task.Status}",
                IsStatusUpdate = true,
                PreviousStatus = prev,
                NewStatus = task.Status.ToString()
            });
        }
        else if (!string.IsNullOrEmpty(dto.StatusComment))
        {
            await _repo.AddCommentAsync(new TaskComment
            {
                TaskId = taskId,
                AuthorLdapUid = requestingUserUid,
                AuthorName = requestingUserName,
                Content = dto.StatusComment,
                IsStatusUpdate = false
            });
        }

        var updated = await _repo.UpdateAsync(task);
        return MapToDto(updated);
    }

    //public async Task<TaskDto> DelegateTaskAsync(Guid taskId, DelegateTaskDto dto,
    //    string delegatingUserUid, string delegatingUserName)
    //{
    //    var task = await _repo.GetByIdAsync(taskId) ?? throw new KeyNotFoundException();
    //    var chain = await _repo.GetDelegationChainAsync(taskId);

    //    var currentAssigneeUid = chain.LastOrDefault()?.ToLdapUid ?? task.AssigneeLdapUid;
    //    if (currentAssigneeUid != delegatingUserUid)
    //        throw new UnauthorizedAccessException("Only the current assignee can delegate this task");

    //    await _repo.AddDelegationAsync(new TaskDelegation
    //    {
    //        TaskId = taskId,
    //        FromLdapUid = delegatingUserUid,
    //        FromName = delegatingUserName,
    //        ToLdapUid = dto.IsOtherAssignee ? null : dto.ToLdapUid,
    //        ToName = dto.IsOtherAssignee ? null : dto.ToName,
    //        IsOtherAssignee = dto.IsOtherAssignee,
    //        ToOtherName = dto.IsOtherAssignee ? dto.ToOtherName : null,
    //        ChainLevel = chain.Count + 1,
    //        Notes = dto.Notes
    //    });

    //    task.Status = TaskStatus.Delegated;
    //    await _repo.UpdateAsync(task);
    //    return MapToDto((await _repo.GetByIdAsync(taskId))!);
    //}

    public async Task<TaskDto> DelegateTaskAsync(Guid taskId, DelegateTaskDto dto,
     string delegatingUserUid, string delegatingUserName)
    {
        var task = await _repo.GetByIdAsync(taskId) ?? throw new KeyNotFoundException();
        var chain = await _repo.GetDelegationChainAsync(taskId);

        bool isOwner = string.Equals(task.CreatedByLdapUid, delegatingUserUid,
            StringComparison.OrdinalIgnoreCase);
        bool isAssignee = string.Equals(task.AssigneeLdapUid, delegatingUserUid,
            StringComparison.OrdinalIgnoreCase);

        if (!isOwner && !isAssignee)
            throw new UnauthorizedAccessException("Only the task owner or current assignee can delegate this task");

        if (task.Status is TaskStatus.Completed or TaskStatus.Cancelled)
            throw new UnauthorizedAccessException("Completed or cancelled tasks cannot be delegated");

        await _repo.AddDelegationAsync(new TaskDelegation
        {
            TaskId = taskId,
            FromLdapUid = delegatingUserUid,
            FromName = delegatingUserName,
            ToLdapUid = dto.IsOtherAssignee ? null : dto.ToLdapUid,
            ToName = dto.IsOtherAssignee ? null : dto.ToName,
            IsOtherAssignee = dto.IsOtherAssignee,
            ToOtherName = dto.IsOtherAssignee ? dto.ToOtherName : null,
            ChainLevel = chain.Count + 1,
            Notes = dto.Notes
        });

        task.AssigneeLdapUid = dto.IsOtherAssignee ? null : dto.ToLdapUid;
        task.AssigneeName = dto.IsOtherAssignee ? null : dto.ToName;
        task.IsOtherAssignee = dto.IsOtherAssignee;
        task.AssigneeOtherName = dto.IsOtherAssignee ? dto.ToOtherName : null;
        task.Status = TaskStatus.Delegated;
        await _repo.UpdateAsync(task);

        await _repo.AddWatcherAsync(new TaskWatcher
        {
            TaskId = taskId,
            LdapUid = delegatingUserUid,
            DisplayName = delegatingUserName
        });

        return MapToDto((await _repo.GetByIdAsync(taskId))!);
    }

    public async Task<TaskCommentDto> AddCommentAsync(Guid taskId, AddCommentDto dto,
        string authorUid, string authorName)
    {
        var task = await _repo.GetByIdAsync(taskId) ?? throw new KeyNotFoundException();
        string? prevStatus = null;

        if (!string.IsNullOrEmpty(dto.NewStatus)
            && Enum.TryParse<TaskStatus>(dto.NewStatus, out var newStatus)
            && newStatus != task.Status)
        {
            prevStatus = task.Status.ToString();
            task.Status = newStatus;
            await _repo.UpdateAsync(task);
        }

        if (!CanChange(task, authorUid))
        {
            bool watching = task.Watchers.Any(w =>
                string.Equals(w.LdapUid, authorUid, StringComparison.OrdinalIgnoreCase));

            if (!watching || !string.IsNullOrEmpty(dto.NewStatus))
                throw new UnauthorizedAccessException("Only the owner or assignee can change the status");
        }

        var comment = await _repo.AddCommentAsync(new TaskComment
        {
            TaskId = taskId,
            AuthorLdapUid = authorUid,
            AuthorName = authorName,
            Content = dto.Content,
            IsStatusUpdate = prevStatus != null,
            PreviousStatus = prevStatus,
            NewStatus = prevStatus != null ? task.Status.ToString() : null
        });

        return MapCommentDto(comment);
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(
        string? filterByAssigneeUid = null, string? department = null) =>
        await _repo.GetDashboardStatsAsync(filterByAssigneeUid, department);

    public async Task DeleteTaskAsync(Guid taskId, string requestingUserUid)
    {
        var task = await _repo.GetByIdAsync(taskId) ?? throw new KeyNotFoundException();
        if (task.CreatedByLdapUid != requestingUserUid)
            throw new UnauthorizedAccessException("Only the task creator can delete a task");
        await _repo.DeleteAsync(taskId);
    }

    // ── Public mapper (used by ChromaController) ───────────────────────
    public static TaskDto MapToDto(PlannerTask task) => new()
    {
        TaskId = task.TaskId,
        Title = task.Title,
        Description = task.Description,
        StartDate = task.StartDate,
        FollowUpDate = task.FollowUpDate,
        Deadline = task.Deadline,
        Priority = task.Priority,
        Status = task.Status,
        Department = task.Department,
        Category = task.Category,
        CreatedByLdapUid = task.CreatedByLdapUid,
        CreatedByName = task.CreatedByName,
        AssigneeLdapUid = task.AssigneeLdapUid,
        AssigneeName = task.AssigneeName,
        IsOtherAssignee = task.IsOtherAssignee,
        AssigneeOtherName = task.AssigneeOtherName,
        IsAiGenerated = task.IsAiGenerated,
        ChromaDocumentId = task.ChromaDocumentId,
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt,
        ParentTaskId = task.ParentTaskId,
        DelegationChain = task.Delegations
            .OrderBy(d => d.ChainLevel)
            .Select(d => new DelegationStepDto
            {
                FromName = d.FromName,
                ToName = d.ToName,
                ToOtherName = d.ToOtherName,
                IsOtherAssignee = d.IsOtherAssignee,
                ChainLevel = d.ChainLevel,
                DelegatedAt = d.DelegatedAt,
                Notes = d.Notes
            }).ToList(),
        Comments = task.Comments
            .OrderBy(c => c.CreatedAt)
            .Select(MapCommentDto).ToList(),
        Watchers = task.Watchers
            .Select(w => new TaskWatcherDto
            {
                LdapUid = w.LdapUid,
                DisplayName = w.DisplayName
            }).ToList()
    };

    private static TaskCommentDto MapCommentDto(TaskComment c) => new()
    {
        CommentId = c.CommentId,
        AuthorName = c.AuthorName,
        AuthorLdapUid = c.AuthorLdapUid,
        Content = c.Content,
        IsStatusUpdate = c.IsStatusUpdate,
        PreviousStatus = c.PreviousStatus,
        NewStatus = c.NewStatus,
        CreatedAt = c.CreatedAt
    };

    public async Task AddWatcherAsync(
    Guid taskId,
    AddWatcherDto dto,
    string currentUid,
    string currentName)
    {
        var task =
            await _repo.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException();

        if (task.CreatedByLdapUid != currentUid)
            throw new UnauthorizedAccessException();

        await _repo.AddWatcherAsync(
            new TaskWatcher
            {
                TaskId = taskId,
                LdapUid = dto.LdapUid,
                DisplayName =
                    dto.DisplayName,
                AddedAt = DateTime.Now
            });
    }

    public async Task RemoveWatcherAsync(
        Guid taskId,
        string watcherUid,
        string currentUid)
    {
        var task =
            await _repo.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException();

        if (task.CreatedByLdapUid != currentUid)
            throw new UnauthorizedAccessException();

        await _repo.RemoveWatcherAsync(
            taskId,
            watcherUid);
    }

    public async Task<List<TaskDto>>
    GetWatchingTasksAsync(
        string currentUid)
    {
        var tasks =
            await _repo.GetWatchingTasksAsync(
                currentUid);

        return tasks
            .Select(MapToDto)
            .ToList();
    }
}