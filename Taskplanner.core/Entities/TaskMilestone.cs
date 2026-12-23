using System.ComponentModel.DataAnnotations.Schema;

namespace Taskplanner.Core.Entities;

[Table("TP_TASKMILESTONE")]
public class TaskMilestone
{
    public Guid MilestoneId { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime TargetDate { get; set; }          // planned date
    public DateTime? Deadline { get; set; }           // latest allowed date
    public string Status { get; set; } = "Pending";
    public string? AssigneeLdapUid { get; set; }      // set when delegated
    public string? AssigneeName { get; set; }
    public DateTime? CompletedAt { get; set; }        // set when Completed or Cancelled (closed)
    public Guid? LinkedTaskId { get; set; }           // the task created for the assignee
}

public record WatcherRef(string Uid, string Name);

[Table("TP_RECURRINGACTIVITY")]
public class RecurringActivity
{
    public Guid ActivityId { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Frequency { get; set; } = "Monthly";
    public DateTime FirstDueDate { get; set; }
    public string AssigneeLdapUid { get; set; } = string.Empty;
    public string AssigneeName { get; set; } = string.Empty;
    public string CreatedByLdapUid { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsActive { get; set; } = true;
    public string Priority { get; set; } = "Medium";   // Low, Medium, High, Critical
    public string? Department { get; set; }
    public string? Category { get; set; }
    public int? FollowUpDaysBefore { get; set; }   // follow-up = due date minus this many days
    public int? IntervalCount { get; set; }        // Custom: every N ...
    public string? IntervalUnit { get; set; }      // Custom: "Weeks" or "Months"
    public string? Months { get; set; }            // SelectedMonths: "1,4,7,10"
    public string? Watchers { get; set; }          // JSON list of WatcherRef
    public DateTime? SkipBefore { get; set; }   // no tasks are auto-created before this date
    public List<WatcherRef> WatcherList() =>
        string.IsNullOrEmpty(Watchers)
            ? new List<WatcherRef>()
            : System.Text.Json.JsonSerializer.Deserialize<List<WatcherRef>>(Watchers) ?? new List<WatcherRef>();

    public IEnumerable<DateTime> DueDatesUpTo(DateTime end)
    {
        var first = FirstDueDate.Date;

        if (Frequency == "SelectedMonths")
        {
            // Same day of month as the first date, in each chosen month of each year
            var months = (Months ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse).Where(m => m is >= 1 and <= 12).Distinct().OrderBy(m => m).ToList();
            for (var y = first.Year; y <= end.Year; y++)
                foreach (var m in months)
                {
                    var d = new DateTime(y, m, Math.Min(first.Day, DateTime.DaysInMonth(y, m)));
                    if (d >= first && d <= end) yield return d;
                }
            yield break;
        }

        var n = 1;
        var weeks = false;
        if (Frequency == "Custom") { n = Math.Max(1, IntervalCount ?? 1); weeks = IntervalUnit == "Weeks"; }
        else n = Frequency switch { "BiMonthly" => 2, "Quarterly" => 3, "HalfYearly" => 6, "Yearly" => 12, _ => 1 };

        // Always count from the first date, so the 31st doesn't drift to the 28th
        for (var i = 0; ; i++)
        {
            var d = weeks ? first.AddDays(i * n * 7) : first.AddMonths(i * n);
            if (d > end) yield break;
            yield return d;
        }
    }
}