using Taskplanner.Core.DTOs;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.Infrastructure.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _repo;

    public TaskService(ITaskRepository repo) => _repo = repo;

    public async Task<TaskDto> CreateTaskAsync(CreateTaskDto dto, string creatorLdapUid, string creatorName)
    {
        var task = new PlannerTask
        {
            Title = dto.Title,
            Description = dto.Description,
            Deadline = dto.Deadline,
            Priority = dto.Priority,
            Status = TaskStatus.Pending,
            CreatedByLdapUid = creatorLdapUid,
            CreatedByName = creatorName,
            AssigneeLdapUid = dto.IsOtherAssignee ? null : dto.AssigneeLdapUid,
            AssigneeName = dto.IsOtherAssignee ? null : dto.AssigneeName,
            IsOtherAssignee = dto.IsOtherAssignee,
            AssigneeOtherName = dto.IsOtherAssignee ? dto.AssigneeOtherName : null
        };

        var created = await _repo.CreateAsync(task);
        return MapToDto(created);
    }

    public async Task<TaskDto?> GetTaskAsync(Guid taskId, string requestingUserUid)
    {
        var task = await _repo.GetByIdAsync(taskId);
        return task == null ? null : MapToDto(task);
    }

    public async Task<TaskListDto> GetTasksAsync(TaskFilterDto filter, string requestingUserUid)
    {
        var (tasks, total) = await _repo.GetFilteredAsync(filter, requestingUserUid);
        var dtos = tasks.Select(MapToDto).ToList();
        var stats = await _repo.GetDashboardStatsAsync();

        return new TaskListDto
        {
            Tasks = dtos,
            TotalCount = total,
            PendingCount = stats.TotalPending,
            OverdueCount = stats.TotalOverdue,
            DueThisWeekCount = stats.DueThisWeek,
            CompletedThisMonthCount = stats.CompletedThisMonth
        };
    }

    public async Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto, string requestingUserUid)
    {
        var task = await _repo.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException($"Task {taskId} not found");

        if (dto.Title != null) task.Title = dto.Title;
        if (dto.Description != null) task.Description = dto.Description;
        if (dto.Deadline.HasValue) task.Deadline = dto.Deadline.Value;
        if (dto.Priority.HasValue) task.Priority = dto.Priority.Value;
        if (dto.Status.HasValue)
        {
            task.Status = dto.Status.Value;
            // Auto-mark overdue if past deadline
            if (task.Status != TaskStatus.Completed && task.Status != TaskStatus.Cancelled
                && task.Deadline < DateTime.UtcNow)
                task.Status = TaskStatus.Overdue;
        }

        var updated = await _repo.UpdateAsync(task);
        return MapToDto(updated);
    }

    public async Task<TaskDto> DelegateTaskAsync(Guid taskId, DelegateTaskDto dto,
        string delegatingUserUid, string delegatingUserName)
    {
        var task = await _repo.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException($"Task {taskId} not found");

        var existingChain = await _repo.GetDelegationChainAsync(taskId);
        var nextLevel = existingChain.Count + 1;

        // Validate: only the current effective assignee can delegate
        var currentAssigneeUid = existingChain.LastOrDefault()?.ToLdapUid ?? task.AssigneeLdapUid;
        if (currentAssigneeUid != delegatingUserUid)
            throw new UnauthorizedAccessException("Only the current assignee can delegate this task");

        var delegation = new TaskDelegation
        {
            TaskId = taskId,
            FromLdapUid = delegatingUserUid,
            FromName = delegatingUserName,
            ToLdapUid = dto.IsOtherAssignee ? null : dto.ToLdapUid,
            ToName = dto.IsOtherAssignee ? null : dto.ToName,
            IsOtherAssignee = dto.IsOtherAssignee,
            ToOtherName = dto.IsOtherAssignee ? dto.ToOtherName : null,
            ChainLevel = nextLevel,
            Notes = dto.Notes
        };

        await _repo.AddDelegationAsync(delegation);

        // Update task status to Delegated
        task.Status = TaskStatus.Delegated;
        await _repo.UpdateAsync(task);

        var refreshed = await _repo.GetByIdAsync(taskId);
        return MapToDto(refreshed!);
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(string? filterByAssigneeUid = null) =>
        await _repo.GetDashboardStatsAsync(filterByAssigneeUid);

    public async Task DeleteTaskAsync(Guid taskId, string requestingUserUid)
    {
        var task = await _repo.GetByIdAsync(taskId)
            ?? throw new KeyNotFoundException($"Task {taskId} not found");

        if (task.CreatedByLdapUid != requestingUserUid)
            throw new UnauthorizedAccessException("Only the task creator can delete a task");

        await _repo.DeleteAsync(taskId);
    }

    private static TaskDto MapToDto(PlannerTask task) => new()
    {
        TaskId = task.TaskId,
        Title = task.Title,
        Description = task.Description,
        Deadline = task.Deadline,
        Priority = task.Priority,
        Status = task.Status,
        CreatedByLdapUid = task.CreatedByLdapUid,
        CreatedByName = task.CreatedByName,
        AssigneeLdapUid = task.AssigneeLdapUid,
        AssigneeName = task.AssigneeName,
        IsOtherAssignee = task.IsOtherAssignee,
        AssigneeOtherName = task.AssigneeOtherName,
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt,
        DelegationChain = task.Delegations.Select(d => new DelegationStepDto
        {
            FromName = d.FromName,
            ToName = d.ToName,
            ToOtherName = d.ToOtherName,
            IsOtherAssignee = d.IsOtherAssignee,
            ChainLevel = d.ChainLevel,
            DelegatedAt = d.DelegatedAt,
            Notes = d.Notes
        }).OrderBy(d => d.ChainLevel).ToList()
    };
}