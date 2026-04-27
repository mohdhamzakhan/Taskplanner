using Microsoft.EntityFrameworkCore;
using Taskplanner.core.Enums;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.Infrastructure.Repositories;

public class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _db;

    public TaskRepository(AppDbContext db) => _db = db;

    public async Task<PlannerTask?> GetByIdAsync(Guid taskId) =>
        await _db.Tasks
            .Include(t => t.Delegations.OrderBy(d => d.ChainLevel))
            .Include(t => t.Alerts)
            .FirstOrDefaultAsync(t => t.TaskId == taskId);

    public async Task<(List<PlannerTask> tasks, int totalCount)> GetFilteredAsync(
        TaskFilterDto filter, string currentUserUid)
    {
        var query = _db.Tasks
            .Include(t => t.Delegations.OrderBy(d => d.ChainLevel))
            .AsQueryable();

        // Assignee filter
        if (!string.IsNullOrEmpty(filter.AssigneeLdapUid))
        {
            query = query.Where(t =>
                t.AssigneeLdapUid == filter.AssigneeLdapUid ||
                t.Delegations.Any(d => d.ToLdapUid == filter.AssigneeLdapUid));
        }

        // Priority filter
        if (filter.Priority.HasValue)
            query = query.Where(t => t.Priority == filter.Priority.Value);

        // Status filter
        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        // Date preset
        var now = DateTime.UtcNow.Date;
        if (filter.DatePreset == "thisweek")
        {
            var endOfWeek = now.AddDays(7 - (int)now.DayOfWeek);
            query = query.Where(t => t.Deadline >= now && t.Deadline <= endOfWeek);
        }
        else if (filter.DatePreset == "nextweek")
        {
            var startOfNext = now.AddDays(7 - (int)now.DayOfWeek + 1);
            var endOfNext = startOfNext.AddDays(6);
            query = query.Where(t => t.Deadline >= startOfNext && t.Deadline <= endOfNext);
        }
        else
        {
            if (filter.DeadlineFrom.HasValue)
                query = query.Where(t => t.Deadline >= filter.DeadlineFrom.Value);
            if (filter.DeadlineTo.HasValue)
                query = query.Where(t => t.Deadline <= filter.DeadlineTo.Value);
        }

        // Search
        if (!string.IsNullOrEmpty(filter.SearchText))
        {
            var term = filter.SearchText.ToLower();
            query = query.Where(t =>
                EF.Functions.Like(t.Title.ToLower(), $"%{term}%") ||
                (t.Description != null && EF.Functions.Like(t.Description.ToLower(), $"%{term}%")));
        }

        var totalCount = await query.CountAsync();

        var tasks = await query
            .OrderBy(t => t.Priority == TaskPriority.Critical ? 0
                        : t.Priority == TaskPriority.High ? 1
                        : t.Priority == TaskPriority.Medium ? 2 : 3)
            .ThenBy(t => t.Deadline)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return (tasks, totalCount);
    }

    public async Task<PlannerTask> CreateAsync(PlannerTask task)
    {
        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return task;
    }

    public async Task<PlannerTask> UpdateAsync(PlannerTask task)
    {
        task.UpdatedAt = DateTime.UtcNow;
        _db.Tasks.Update(task);
        await _db.SaveChangesAsync();
        return task;
    }

    public async Task DeleteAsync(Guid taskId)
    {
        var task = await _db.Tasks.FindAsync(taskId);
        if (task != null)
        {
            _db.Tasks.Remove(task);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<List<TaskDelegation>> GetDelegationChainAsync(Guid taskId) =>
        await _db.TaskDelegations
            .Where(d => d.TaskId == taskId)
            .OrderBy(d => d.ChainLevel)
            .ToListAsync();

    public async Task<TaskDelegation> AddDelegationAsync(TaskDelegation delegation)
    {
        _db.TaskDelegations.Add(delegation);
        await _db.SaveChangesAsync();
        return delegation;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(string? assigneeLdapUid = null)
    {
        var query = _db.Tasks.AsQueryable();
        if (!string.IsNullOrEmpty(assigneeLdapUid))
            query = query.Where(t => t.AssigneeLdapUid == assigneeLdapUid ||
                t.Delegations.Any(d => d.ToLdapUid == assigneeLdapUid));

        var now = DateTime.UtcNow.Date;
        var endOfWeek = now.AddDays(7 - (int)now.DayOfWeek);
        var startOfNextWeek = endOfWeek.AddDays(1);
        var endOfNextWeek = startOfNextWeek.AddDays(6);
        var startOfMonth = new DateTime(now.Year, now.Month, 1);

        var allTasks = await query.Include(t => t.Delegations).ToListAsync();

        var dto = new DashboardStatsDto
        {
            TotalTasks = allTasks.Count,
            TotalPending = allTasks.Count(t => t.Status == TaskStatus.Pending || t.Status == TaskStatus.InProgress),
            TotalOverdue = allTasks.Count(t => t.Deadline < DateTime.UtcNow && t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled),
            DueThisWeek = allTasks.Count(t => t.Deadline >= now && t.Deadline <= endOfWeek && t.Status != TaskStatus.Completed),
            DueNextWeek = allTasks.Count(t => t.Deadline >= startOfNextWeek && t.Deadline <= endOfNextWeek && t.Status != TaskStatus.Completed),
            CompletedThisMonth = allTasks.Count(t => t.Status == TaskStatus.Completed && t.UpdatedAt >= startOfMonth),

            ByPriority = allTasks
                .Where(t => t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled)
                .GroupBy(t => t.Priority.ToString())
                .Select(g => new PriorityCountDto { Priority = g.Key, Count = g.Count() })
                .ToList(),

            ByStatus = allTasks
                .GroupBy(t => t.Status.ToString())
                .Select(g => new StatusCountDto { Status = g.Key, Count = g.Count() })
                .ToList(),

            WeeklyCompletion = Enumerable.Range(0, 8).Select(i =>
            {
                var weekStart = now.AddDays(-(int)now.DayOfWeek - (7 * (7 - i)));
                var weekEnd = weekStart.AddDays(6);
                return new WeeklyCompletionDto
                {
                    Week = weekStart.ToString("MMM dd"),
                    Completed = allTasks.Count(t => t.Status == TaskStatus.Completed && t.UpdatedAt >= weekStart && t.UpdatedAt <= weekEnd),
                    Created = allTasks.Count(t => t.CreatedAt >= weekStart && t.CreatedAt <= weekEnd)
                };
            }).ToList(),

            AssigneeWorkload = allTasks
                .Where(t => !string.IsNullOrEmpty(t.AssigneeName) || !string.IsNullOrEmpty(t.AssigneeOtherName))
                .GroupBy(t => t.IsOtherAssignee ? (t.AssigneeOtherName ?? "Other") : (t.AssigneeName ?? "Unknown"))
                .Select(g => new AssigneeWorkloadDto
                {
                    AssigneeName = g.Key,
                    PendingTasks = g.Count(t => t.Status == TaskStatus.Pending || t.Status == TaskStatus.InProgress),
                    OverdueTasks = g.Count(t => t.Deadline < DateTime.UtcNow && t.Status != TaskStatus.Completed)
                })
                .OrderByDescending(a => a.PendingTasks)
                .Take(10)
                .ToList()
        };

        return dto;
    }

    public async Task<List<PlannerTask>> GetTasksDueSoonAsync(int daysAhead)
    {
        var from = DateTime.UtcNow.Date;
        var to = from.AddDays(daysAhead);
        return await _db.Tasks
            .Where(t => t.Deadline >= from && t.Deadline <= to &&
                        t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled)
            .ToListAsync();
    }

    public async Task<List<PlannerTask>> GetOverdueTasksAsync() =>
        await _db.Tasks
            .Where(t => t.Deadline < DateTime.UtcNow &&
                        t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled)
            .ToListAsync();
}