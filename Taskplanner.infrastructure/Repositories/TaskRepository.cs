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
            .Include(t => t.Comments.OrderBy(c => c.CreatedAt))
            .Include(t => t.Watchers)
            .FirstOrDefaultAsync(t => t.TaskId == taskId);

    public async Task<(List<PlannerTask> tasks, int totalCount)>
    GetFilteredAsync(
        TaskFilterDto filter,
        string currentUserUid)
    {
        var query = _db.Tasks
            .Include(t =>
                t.Delegations
                 .OrderBy(d =>
                    d.ChainLevel))
            .Include(t =>
                t.Watchers)
            .AsQueryable();
        // ====================================
        // View Filter
        // ====================================
        if (filter.View == "mine")
        {
            query = Mine(
                query,
                string.IsNullOrWhiteSpace(filter.AssigneeLdapUid)
                    ? currentUserUid
                    : filter.AssigneeLdapUid);
        }
        else
        {
            // Tasks accessible to the current user
            query = query.Where(t =>
                t.CreatedByLdapUid == currentUserUid
                || t.AssigneeLdapUid == currentUserUid
                || t.Delegations.Any(d =>
                    d.ToLdapUid == currentUserUid)
                || t.Watchers.Any(w =>
                    w.LdapUid == currentUserUid));

            if (filter.View == "assigned")
            {
                query = query.Where(t =>
                    t.AssigneeLdapUid == currentUserUid);
            }

            // Explicit Assignee Filter
            if (!string.IsNullOrWhiteSpace(filter.AssigneeLdapUid))
            {
                query = query.Where(t =>
                    t.AssigneeLdapUid == filter.AssigneeLdapUid);
            }
        }


        // ====================================
        // Priority
        // ====================================
        if (filter.Priority.HasValue)
        {
            query = query.Where(t =>
                t.Priority ==
                filter.Priority.Value);
        }

        // ====================================
        // Status
        // ====================================
        if (filter.Status.HasValue)
        {
            query = query.Where(t =>
                t.Status ==
                filter.Status.Value);
        }

        // ====================================
        // Department
        // ====================================
        if (!string.IsNullOrWhiteSpace(
            filter.Department))
        {
            query = query.Where(t =>
                t.Department ==
                filter.Department);
        }

        // ====================================
        // Date Filters
        // ====================================
        var today =
            DateTime.Today;

        if (filter.DatePreset == "thisweek")
        {
            var endOfWeek = today.AddDays(7 - (int)today.DayOfWeek);
            query = query.Where(t =>
                t.Status != TaskStatus.Completed &&
                t.Status != TaskStatus.Cancelled &&
                t.Deadline.Date >= today &&
                t.Deadline.Date <= endOfWeek);
        }
        else if (filter.DatePreset ==
                 "nextweek")
        {
            var start =
                today.AddDays(
                    7 -
                    (int)today.DayOfWeek + 1);

            var end =
                start.AddDays(6);

            query = query.Where(t =>
                t.Deadline.Date >= start &&
                t.Deadline.Date <= end);
        }
        else
        {
            if (filter.DeadlineFrom.HasValue)
            {
                query = query.Where(t =>
                    t.Deadline.Date >=
                    filter.DeadlineFrom.Value.Date);
            }

            if (filter.DeadlineTo.HasValue)
            {
                query = query.Where(t =>
                    t.Deadline.Date <=
                    filter.DeadlineTo.Value.Date);
            }
        }


        // ====================================
        // Overdue
        // ====================================
        if (filter.IsOverdue == true)
        {
            query = query.Where(t =>
                        t.Status != TaskStatus.Cancelled &&
                        t.Status != TaskStatus.Completed &&
                        t.Deadline.Date < today);
        }
        if (filter.ExcludeOverdue == true)
        {
            query = query.Where(t =>
                t.Deadline.Date >= today);
        }

        // ====================================
        // Search
        // ====================================
        if (!string.IsNullOrWhiteSpace(
            filter.SearchText))
        {
            var term =
                filter.SearchText
                    .Trim()
                    .ToLower();

            query = query.Where(t =>
                EF.Functions.Like(
                    t.Title.ToLower(),
                    $"%{term}%")
                ||
                (
                    t.Description != null &&
                    EF.Functions.Like(
                        t.Description.ToLower(),
                        $"%{term}%")
                ));
        }

        if (filter.ExcludeCompleted == true)
        {
            query = query.Where(t =>
                t.Status != TaskStatus.Completed);
        }

        // ====================================
        // Count
        // ====================================
        var total =
            await query.CountAsync();

        // ====================================
        // Paging + Sorting
        // ====================================
        var tasks =
            await query
            .OrderBy(t =>
                t.Priority ==
                TaskPriority.Critical ? 0 :

                t.Priority ==
                TaskPriority.High ? 1 :

                t.Priority ==
                TaskPriority.Medium ? 2 : 3)

            .ThenBy(t =>
                t.Deadline)

            .ThenByDescending(t =>
                t.CreatedAt)

            .Skip(
                (filter.Page - 1)
                * filter.PageSize)

            .Take(
                filter.PageSize)

            .ToListAsync();

        return (tasks, total);
    }

    public async Task<PlannerTask> CreateAsync(PlannerTask task) { _db.Tasks.Add(task); await _db.SaveChangesAsync(); return task; }
    public async Task<PlannerTask> UpdateAsync(PlannerTask task)
    {
        task.UpdatedAt = DateTime.Now;
        _db.Tasks.Update(task);

        // Keep the milestone this task belongs to in step with it
        if (task.ParentTaskId.HasValue)
        {
            var m = await _db.TaskMilestones.FirstOrDefaultAsync(x => x.LinkedTaskId == task.TaskId);
            if (m != null)
            {
                var closed = task.Status is TaskStatus.Completed or TaskStatus.Cancelled;
                m.Status = task.Status == TaskStatus.Overdue ? "Pending" : task.Status.ToString();
                m.CompletedAt = closed ? m.CompletedAt ?? DateTime.Now : null;
                m.AssigneeLdapUid = task.AssigneeLdapUid;
                m.AssigneeName = task.IsOtherAssignee ? task.AssigneeOtherName : task.AssigneeName;
            }
        }
        await _db.SaveChangesAsync();
        return task;
    }
    public async Task DeleteAsync(Guid taskId) { var t = await _db.Tasks.FindAsync(taskId); if (t != null) { _db.Tasks.Remove(t); await _db.SaveChangesAsync(); } }

    public async Task<List<TaskDelegation>> GetDelegationChainAsync(Guid taskId) =>
        await _db.TaskDelegations.Where(d => d.TaskId == taskId).OrderBy(d => d.ChainLevel).ToListAsync();

    public async Task<TaskDelegation> AddDelegationAsync(TaskDelegation d) { _db.TaskDelegations.Add(d); await _db.SaveChangesAsync(); return d; }

    public async Task<bool> ExistsByChromaDocumentIdAsync(string chromaDocumentId)
    {
        if (string.IsNullOrWhiteSpace(chromaDocumentId))
            return false;

        var count = await _db.Tasks
            .CountAsync(t =>
                t.ChromaDocumentId == chromaDocumentId);

        return count > 0;
    }
    private static IQueryable<PlannerTask> Mine(IQueryable<PlannerTask> q, string uid) =>
    q.Where(t => t.AssigneeLdapUid == uid
              || t.Delegations.Any(d => d.FromLdapUid == uid));
    public async Task<TaskComment> AddCommentAsync(TaskComment comment) 
    { 
        _db.TaskComments.Add(comment); 
        await _db.SaveChangesAsync(); 
        return comment; 
    }

    public async Task<TaskWatcher> AddWatcherAsync(TaskWatcher watcher)
    {
        var count = await _db.TaskWatchers.CountAsync(w =>
            w.TaskId == watcher.TaskId && w.LdapUid == watcher.LdapUid);

        if (count == 0)
        {
            _db.TaskWatchers.Add(watcher);
            await _db.SaveChangesAsync();
        }
        return watcher;
    }

    public async Task RemoveWatcherAsync(Guid taskId, string ldapUid)
    {
        var w = await _db.TaskWatchers.FirstOrDefaultAsync(x => x.TaskId == taskId && x.LdapUid == ldapUid);
        if (w != null) { _db.TaskWatchers.Remove(w); await _db.SaveChangesAsync(); }
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(
        string? userUid = null,
        string? department = null)
    {
        var query = _db.Tasks
    .Include(t => t.Delegations)
    .Include(t => t.Watchers)
    .AsQueryable();



        // =====================================================
        // SECURITY / VISIBILITY FILTER
        // =====================================================
        //if (!string.IsNullOrWhiteSpace(userUid))
        //{
        //    query = query.Where(t =>
        //        t.CreatedByLdapUid == userUid
        //        ||
        //        t.AssigneeLdapUid == userUid
        //        ||
        //        t.Delegations.Any(d =>
        //            d.ToLdapUid == userUid));
        //}

        query = Mine(query, userUid ?? "");

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(t =>
                t.Department == department);
        }

        var today = DateTime.Today;

        var endOfWeek =
            today.AddDays(
                7 - (int)today.DayOfWeek);

        var startOfNextWeek =
            endOfWeek.AddDays(1);

        var endOfNextWeek =
            startOfNextWeek.AddDays(6);

        var startOfMonth =
            new DateTime(
                today.Year,
                today.Month,
                1);

        var all = await query.ToListAsync();

        // =====================================================
        // MAIN COUNTS
        // =====================================================

        int totalTasks =
            all.Count;

        int totalPending =
            all.Count(t =>
                t.Status ==
                TaskStatus.Pending);

        int inProgress =
            all.Count(t =>
                t.Status == TaskStatus.InProgress &&
                t.Deadline.Date >= today);

        int overdue =
    all.Count(t =>
        t.Status != TaskStatus.Cancelled &&
        t.Status != TaskStatus.Completed &&
        t.Deadline.Date < today);

        int dueThisWeek =
            all.Count(t =>
                t.Status != TaskStatus.Completed &&
                t.Status != TaskStatus.Cancelled &&
                t.Deadline.Date >= today &&
                t.Deadline.Date <= endOfWeek);

        int dueNextWeek =
            all.Count(t =>
                t.Status != TaskStatus.Completed &&
                t.Status != TaskStatus.Cancelled &&
                t.Deadline.Date >= startOfNextWeek &&
                t.Deadline.Date <= endOfNextWeek);

        int completedThisMonth =
            all.Count(t =>
                t.Status == TaskStatus.Completed);

        // =====================================================
        // CHARTS
        // =====================================================

        var byPriority =
            all.Where(t =>
                    t.Status != TaskStatus.Completed &&
                    t.Status != TaskStatus.Cancelled)
               .GroupBy(t =>
                    t.Priority.ToString())
               .Select(g =>
                    new PriorityCountDto
                    {
                        Priority = g.Key,
                        Count = g.Count()
                    })
               .OrderByDescending(x =>
                    x.Count)
               .ToList();

        var byStatus =
            all.GroupBy(t =>
                    t.Status.ToString())
               .Select(g =>
                    new StatusCountDto
                    {
                        Status = g.Key,
                        Count = g.Count()
                    })
               .OrderByDescending(x =>
                    x.Count)
               .ToList();

        var byDepartment =
            all.Where(t =>
                    !string.IsNullOrWhiteSpace(
                        t.Department))
               .GroupBy(t =>
                    t.Department!)
               .Select(g =>
                    new DepartmentCountDto
                    {
                        Department = g.Key,
                        Count = g.Count()
                    })
               .OrderByDescending(x =>
                    x.Count)
               .ToList();

        // =====================================================
        // WEEKLY TREND (LAST 8 WEEKS)
        // =====================================================

        var weeklyCompletion =
            Enumerable.Range(0, 8)
                .Select(i =>
                {
                    var weekStart =
                        today.AddDays(
                            -(int)today.DayOfWeek
                            - (7 * (7 - i)));

                    var weekEnd =
                        weekStart.AddDays(6);

                    return new WeeklyCompletionDto
                    {
                        Week =
                            weekStart.ToString(
                                "dd MMM"),

                        Completed =
                            all.Count(t =>
                                t.Status ==
                                TaskStatus.Completed &&
                                t.UpdatedAt.Date >= weekStart &&
                                t.UpdatedAt.Date <= weekEnd),

                        Created =
                            all.Count(t =>
                                t.CreatedAt.Date >= weekStart &&
                                t.CreatedAt.Date <= weekEnd)
                    };
                })
                .ToList();

        // =====================================================
        // WORKLOAD
        // =====================================================

        var assigneeWorkload =
            all.Where(t =>
                    !string.IsNullOrWhiteSpace(
                        t.AssigneeName)
                    ||
                    !string.IsNullOrWhiteSpace(
                        t.AssigneeOtherName))
               .GroupBy(t =>
                    t.IsOtherAssignee
                        ? (t.AssigneeOtherName ?? "Other")
                        : (t.AssigneeName ?? "Unknown"))
               .Select(g =>
                    new AssigneeWorkloadDto
                    {
                        AssigneeName = g.Key,

                        PendingTasks =
                            g.Count(t =>
                                t.Status == TaskStatus.Pending ||
                                t.Status == TaskStatus.InProgress ||
                                t.Status == TaskStatus.Delegated),

                        OverdueTasks =
                            g.Count(t =>
                                t.Status != TaskStatus.Completed &&
                                t.Status != TaskStatus.Cancelled &&
                                t.Deadline.Date < today)
                    })
               .OrderByDescending(x =>
                    x.PendingTasks)
               .ThenByDescending(x =>
                    x.OverdueTasks)
               .Take(10)
               .ToList();

        // =====================================================
        // RETURN
        // =====================================================

        return new DashboardStatsDto
        {
            TotalTasks = totalTasks,
            TotalPending = totalPending,
            InProgress = inProgress,
            TotalOverdue = overdue,
            DueThisWeek = dueThisWeek,
            DueNextWeek = dueNextWeek,
            CompletedThisMonth = completedThisMonth,

            ByPriority = byPriority,
            ByStatus = byStatus,
            ByDepartment = byDepartment,
            WeeklyCompletion = weeklyCompletion,
            AssigneeWorkload = assigneeWorkload
        };
    }

    public async Task<List<PlannerTask>> GetTasksDueSoonAsync(int daysAhead)
    {
        var from = DateTime.Now.Date;
        var to = from.AddDays(daysAhead);
        return await _db.Tasks.Where(t => t.Deadline >= from && t.Deadline <= to &&
            t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled).ToListAsync();
    }

    public async Task<List<PlannerTask>> GetOverdueTasksAsync() =>
        await _db.Tasks.Where(t => t.Deadline < DateTime.Now &&
            t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled).ToListAsync();

    public async Task<List<PlannerTask>> GetFollowUpTasksAsync()
    {
        var today = DateTime.Now.Date;
        return await _db.Tasks.Where(t => t.FollowUpDate.HasValue &&
            t.FollowUpDate.Value.Date == today &&
            t.Status != TaskStatus.Completed && t.Status != TaskStatus.Cancelled).ToListAsync();
    }
    public async Task<List<PlannerTask>>
    GetWatchingTasksAsync(string currentUid)
    {
        return await _db.Tasks
            .Include(t => t.Watchers)
            .Include(t => t.Delegations)
            .Where(t =>
                t.Watchers.Any(w =>
                    w.LdapUid == currentUid)

                && t.CreatedByLdapUid != currentUid

                && t.AssigneeLdapUid != currentUid

                && !t.Delegations.Any(d =>
                    d.ToLdapUid == currentUid)
            )
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}