using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.API.Controllers;

public record NewMilestone(string Title, DateTime TargetDate, DateTime Deadline);
public record MilestoneChange(string? Status, string? AssigneeLdapUid, string? AssigneeName);

// There is deliberately no DELETE: cancel a milestone instead
[ApiController]
[Authorize]
[Route("api/tasks/{taskId:guid}/milestones")]
public class MilestonesController : ControllerBase
{
    private static readonly string[] Statuses = { "Pending", "InProgress", "Completed", "Cancelled" };
    private readonly AppDbContext _db;
    public MilestonesController(AppDbContext db) => _db = db;

    private string Uid => User.FindFirstValue("uid") ?? "";
    private bool Me(string? a) => string.Equals(a, Uid, StringComparison.OrdinalIgnoreCase);
    private ObjectResult Denied() => StatusCode(403, new { message = "You can't change this milestone" });

    private Task<PlannerTask?> FindTask(Guid id) =>
        _db.Tasks.Include(t => t.Watchers).FirstOrDefaultAsync(t => t.TaskId == id);

    private bool Manages(PlannerTask t) => Me(t.CreatedByLdapUid) || Me(t.AssigneeLdapUid);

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

        _db.TaskMilestones.Add(new TaskMilestone
        {
            TaskId = taskId,
            Title = dto.Title.Trim(),
            TargetDate = dto.TargetDate.Date,
            Deadline = dto.Deadline.Date
        });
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
        if (!Manages(task) && !Me(item.AssigneeLdapUid)) return Denied();

        if (!string.IsNullOrEmpty(dto.AssigneeLdapUid))
        {
            item.AssigneeLdapUid = dto.AssigneeLdapUid;
            item.AssigneeName = dto.AssigneeName;
            item.Status = "Delegated";
            item.CompletedAt = null;
            // Watching lets the new person find the task
            if (!task.Watchers.Any(w => w.LdapUid == dto.AssigneeLdapUid))
                _db.TaskWatchers.Add(new TaskWatcher
                {
                    TaskId = taskId,
                    LdapUid = dto.AssigneeLdapUid,
                    DisplayName = dto.AssigneeName ?? dto.AssigneeLdapUid
                });
        }
        else if (Statuses.Contains(dto.Status))
        {
            item.Status = dto.Status!;
            item.CompletedAt = dto.Status is "Completed" or "Cancelled" ? DateTime.Now : null;
        }
        else return BadRequest(new { message = "Unknown status" });

        await _db.SaveChangesAsync();
        return Ok();
    }
}