using Microsoft.EntityFrameworkCore;
using Taskplanner.core.Enums;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.Infrastructure.Hangfire;

public class RecurringTaskJob
{
    // Tasks are normally created this many days before they are due
    private const int CreateDaysAhead = 15;
    private readonly AppDbContext _db;
    public RecurringTaskJob(AppDbContext db) => _db = db;

    public async Task RunAsync()
    {
        var activities = await _db.RecurringActivities.Where(a => a.IsActive).ToListAsync();

        foreach (var a in activities)
        {
            var made = await _db.Tasks.Where(t => t.RecurringActivityId == a.ActivityId)
                .Select(t => t.RecurringDueDate).ToListAsync();

            foreach (var due in a.DueDatesUpTo(DateTime.Today.AddDays(CreateDaysAhead)))
                if (due >= StartFrom(a) && !made.Contains(due))
                    _db.Tasks.Add(Build(a, due));
        }
        await _db.SaveChangesAsync();
    }

    private static DateTime StartFrom(RecurringActivity a) =>
    a.SkipBefore > a.CreatedAt.Date ? a.SkipBefore.Value : a.CreatedAt.Date;

    // Past due dates that never got a task
    public async Task<List<DateTime>> MissedDatesAsync(RecurringActivity a)
    {
        var made = await _db.Tasks.Where(t => t.RecurringActivityId == a.ActivityId)
            .Select(t => t.RecurringDueDate).ToListAsync();

        return a.DueDatesUpTo(DateTime.Today.AddDays(-1))
            .Where(d => d >= StartFrom(a) && !made.Contains(d)).ToList();
    }

    // Creates one occurrence now, regardless of how far away it is.
    // Returns false if it isn't a real due date of this activity or already exists.
    public async Task<bool> CreateNowAsync(RecurringActivity a, DateTime due)
    {
        due = due.Date;
        if (!a.IsActive || !a.DueDatesUpTo(due).Contains(due)) return false;
        // CountAsync instead of AnyAsync: Any can generate SQL some Oracle versions reject
        if (await _db.Tasks.CountAsync(t => t.RecurringActivityId == a.ActivityId
                                         && t.RecurringDueDate == due) > 0) return false;

        _db.Tasks.Add(Build(a, due));
        await _db.SaveChangesAsync();
        return true;
    }

    // Weekly schedules need the day in the name to tell tasks apart
    public static string TitleFor(RecurringActivity a, DateTime due) =>
        a.Frequency == "Custom" && a.IntervalUnit == "Weeks"
            ? $"{a.Title} ({due:dd MMM yyyy})" : $"{a.Title} ({due:MMM yyyy})";

    private static PlannerTask Build(RecurringActivity a, DateTime due)
    {
        var task = new PlannerTask
        {
            Title = TitleFor(a, due),
            StartDate = DateTime.Now,
            Deadline = due.AddHours(18),
            Priority = Enum.TryParse<TaskPriority>(a.Priority, out var p) ? p : TaskPriority.Medium,
            Department = a.Department,
            Category = a.Category,
            FollowUpDate = a.FollowUpDaysBefore.HasValue
                ? due.AddDays(-a.FollowUpDaysBefore.Value).AddHours(9) : null,
            AssigneeLdapUid = a.AssigneeLdapUid,
            AssigneeName = a.AssigneeName,
            CreatedByLdapUid = a.CreatedByLdapUid,
            CreatedByName = a.CreatedByName,
            RecurringActivityId = a.ActivityId,
            RecurringDueDate = due
        };
        task.Watchers.Add(new TaskWatcher
        {
            TaskId = task.TaskId,
            LdapUid = a.CreatedByLdapUid,
            DisplayName = a.CreatedByName
        });
        // Everyone chosen as a watcher on the activity watches each task it creates
        foreach (var w in a.WatcherList())
            if (!task.Watchers.Any(x => string.Equals(x.LdapUid, w.Uid, StringComparison.OrdinalIgnoreCase)))
                task.Watchers.Add(new TaskWatcher { TaskId = task.TaskId, LdapUid = w.Uid, DisplayName = w.Name });

        return task;
    }
}