// Put in: Taskplanner.core/Entities/AuditEntities.cs
namespace Taskplanner.Core.Entities;

// Audit LOG: who did what, and when
public class AuditLog
{
    public Guid AuditLogId { get; set; } = Guid.NewGuid();
    public string UserUid { get; set; } = "";
    public string? UserName { get; set; }
    public string Action { get; set; } = "";     // Login, LoginFailed, Logout, POST, PUT, DELETE
    public string? Path { get; set; }
    public int StatusCode { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

// Audit TRAIL: what changed in the data
public class AuditTrail
{
    public Guid AuditTrailId { get; set; } = Guid.NewGuid();
    public string UserUid { get; set; } = "";
    public string? UserName { get; set; }
    public string EntityName { get; set; } = "";
    public string? EntityId { get; set; }
    public string? TaskId { get; set; }          // groups a task with its comments, watchers, milestones
    public string Operation { get; set; } = "";  // Added, Modified, Deleted
    public string Changes { get; set; } = "";    // JSON: { "Field": { "old": x, "new": y } }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}