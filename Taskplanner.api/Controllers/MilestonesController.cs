using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.API.Controllers;

public record NewMilestone(string Title, DateTime TargetDate, DateTime Deadline,
    string? AssigneeLdapUid = null, string? AssigneeName = null);
public record MilestoneChange(string? Status, string? AssigneeLdapUid, string? AssigneeName);

// There is deliberately no DELETE: cancel a milestone instead.
// A milestone with an assignee becomes a real task for that person (see Link).
[ApiController]
[Authorize]
[Route("api/tasks/{taskId:guid}/milestones")]
public class MilestonesController : ControllerBase
{
    private static readonly string[] Statuses = { "Pending", "InProgress", "Completed", "Cancelled" };
    private readonly AppDbContext _db;
    public MilestonesController(AppDbContext db) => _db = db;

    private string Uid => User.FindFirstValue("uid") ?? "";
    private string Name => User.FindFirstValue("displayName") ?? Uid;
    private bool Me(string? a) => string.Equals(a, Uid, StringComparison.OrdinalIgnoreCase);
    private ObjectResult Denied() => StatusCode(403, new { message = "You can't change this milestone" });

    private Task<PlannerTask?> FindTask(Guid id) =>
        _db.Tasks.Include(t => t.Watchers).FirstOrDefaultAsync(t => t.TaskId == id);

    private bool Manages(PlannerTask t) => Me(t.CreatedByLdapUid) || Me(t.AssigneeLdapUid);

    // Creates the person's task and links it to the milestone. The caller saves.
    private void Link(PlannerTask parent, TaskMilestone m, string uid, string name)
    {
        var child = new PlannerTask
        {
            Title = m.Title,
            Description = $"Milestone of: {parent.Title}",
            StartDate = DateTime.Now,
            FollowUpDate = m.TargetDate.Date.AddHours(9),          // the planned date
            Deadline = (m.Deadline ?? m.TargetDate).Date.AddHours(18),
            Priority = parent.Priority,
            Department = parent.Department,
            Category = parent.Category,
            AssigneeLdapUid = uid,
            AssigneeName = name,
            CreatedByLdapUid = Uid,
            CreatedByName = Name,
            ParentTaskId = parent.TaskId
        };

        // The person who assigned it and the parent's people can follow it
        var followers = new[] { (Uid, Name),
                (parent.CreatedByLdapUid, parent.CreatedByName),
                (parent.AssigneeLdapUid ?? "", parent.AssigneeName ?? "") }
            .Where(p => p.Item1 != "")
            .GroupBy(p => p.Item1.ToLower()).Select(g => g.First());
        foreach (var (u, n) in followers)
            child.Watchers.Add(new TaskWatcher { TaskId = child.TaskId, LdapUid = u, DisplayName = n });

        _db.Tasks.Add(child);
        m.LinkedTaskId = child.TaskId;
        m.AssigneeLdapUid = uid;
        m.AssigneeName = name;
        m.Status = "Pending";
        m.CompletedAt = null;
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid taskId)
    {
        var task = await FindTask(taskId);
        if (task == null) return NotFound();
        if (!Manages(task) && !task.Watchers.Any(w => Me(w.LdapUid))) return Denied();

        return Ok(await _db.TaskMilestones.Where(m => m.TaskId == taskId)
            .OrderBy(m => m.TargetDate).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Add(Guid taskId, NewMilestone dto)
    {
        var task = await FindTask(taskId);
        if (task == null) return NotFound();
        if (!Manages(task)) return Denied();
        if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length > 300)
            return BadRequest(new { message = "Enter a title up to 300 characters" });
        if (dto.TargetDate.Date > dto.Deadline.Date || dto.Deadline.Date > task.Deadline.Date)
            return BadRequest(new { message = "Use target date, then milestone deadline, then task deadline" });

        var m = new TaskMilestone
        {
            TaskId = taskId,
            Title = dto.Title.Trim(),
            TargetDate = dto.TargetDate.Date,
            Deadline = dto.Deadline.Date
        };
        if (!string.IsNullOrEmpty(dto.AssigneeLdapUid))
            Link(task, m, dto.AssigneeLdapUid, dto.AssigneeName ?? dto.AssigneeLdapUid);

        _db.TaskMilestones.Add(m);
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Change(Guid taskId, Guid id, MilestoneChange dto)
    {
        var task = await FindTask(taskId);
        var item = await _db.TaskMilestones
            .FirstOrDefaultAsync(m => m.MilestoneId == id && m.TaskId == taskId);
        if (task == null || item == null) return NotFound();

        if (item.LinkedTaskId != null)
            return BadRequest(new { message = "This milestone is a task. Change it from its task page." });

        if (!string.IsNullOrEmpty(dto.AssigneeLdapUid))
        {
            if (!Manages(task)) return Denied();
            Link(task, item, dto.AssigneeLdapUid, dto.AssigneeName ?? dto.AssigneeLdapUid);
        }
        else if (Statuses.Contains(dto.Status))
        {
            if (!Manages(task) && !Me(item.AssigneeLdapUid)) return Denied();
            item.Status = dto.Status!;
            item.CompletedAt = dto.Status is "Completed" or "Cancelled" ? DateTime.Now : null;
        }
        else return BadRequest(new { message = "Unknown status" });

        await _db.SaveChangesAsync();
        return Ok();
    }
}