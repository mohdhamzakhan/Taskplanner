using System.ComponentModel.DataAnnotations.Schema;

namespace Taskplanner.Core.Entities;

[Table("TP_TASKMILESTONE")]
public class TaskMilestone
{
    public Guid MilestoneId { get; set; } = Guid.NewGuid();
    public Guid TaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime TargetDate { get; set; }
    public DateTime? CompletedAt { get; set; }   // null = still open
}