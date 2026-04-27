
namespace Taskplanner.core.Enums
{
    public enum TaskPriority
    {
        Low = 1,
        Medium = 2,
        High = 3,
        Critical = 4
    }

    public enum TaskStatus
    {
        Pending,
        InProgress,
        Delegated,
        Completed,
        Overdue,
        Cancelled
    }
}
