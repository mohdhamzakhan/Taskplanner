using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.API.Controllers
{
    public record MilestoneDto(string Title, DateTime TargetDate, bool Done);

    [ApiController]
    [Authorize]
    [Route("api/tasks/{taskId:guid}/milestones")]
    public class MilestonesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public MilestonesController(AppDbContext db) => _db = db;

        private string Uid => User.FindFirstValue("uid") ?? "";

        private static bool Same(string? a, string b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private Task<PlannerTask?> FindTask(Guid id) =>
            _db.Tasks.Include(t => t.Watchers).FirstOrDefaultAsync(t => t.TaskId == id);

        private bool CanEdit(PlannerTask t) =>
            Same(t.CreatedByLdapUid, Uid) || Same(t.AssigneeLdapUid, Uid);

        private ObjectResult Denied(string message) => StatusCode(403, new { message });

        private string? Check(MilestoneDto dto, PlannerTask task)
        {
            if (string.IsNullOrWhiteSpace(dto.Title)) return "Enter a milestone title";
            if (dto.Title.Length > 300) return "Title is too long (300 characters max)";
            if (dto.TargetDate.Date > task.Deadline.Date) return "Target date is after the task deadline";
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> List(Guid taskId)
        {
            var task = await FindTask(taskId);
            if (task == null) return NotFound();
            if (!CanEdit(task) && !task.Watchers.Any(w => Same(w.LdapUid, Uid)))
                return Denied("You don't have access to this task");

            return Ok(await _db.TaskMilestones
                .Where(m => m.TaskId == taskId)
                .OrderBy(m => m.TargetDate)
                .ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Add(Guid taskId, MilestoneDto dto)
        {
            var task = await FindTask(taskId);
            if (task == null) return NotFound();
            if (!CanEdit(task)) return Denied("Only the owner or assignee can add milestones");
            if (Check(dto, task) is { } error) return BadRequest(new { message = error });

            _db.TaskMilestones.Add(new TaskMilestone
            {
                TaskId = taskId,
                Title = dto.Title.Trim(),
                TargetDate = dto.TargetDate.Date
            });
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid taskId, Guid id, MilestoneDto dto)
        {
            var task = await FindTask(taskId);
            var item = await _db.TaskMilestones
                .FirstOrDefaultAsync(m => m.MilestoneId == id && m.TaskId == taskId);
            if (task == null || item == null) return NotFound();
            if (!CanEdit(task)) return Denied("Only the owner or assignee can update milestones");

            // Ticking an item off stays possible even if the task deadline was moved earlier
            if (dto.TargetDate.Date != item.TargetDate.Date && Check(dto, task) is { } error)
                return BadRequest(new { message = error });

            item.TargetDate = dto.TargetDate.Date;
            item.CompletedAt = dto.Done ? item.CompletedAt ?? DateTime.Now : null;
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid taskId, Guid id)
        {
            var task = await FindTask(taskId);
            var item = await _db.TaskMilestones
                .FirstOrDefaultAsync(m => m.MilestoneId == id && m.TaskId == taskId);
            if (task == null || item == null) return NotFound();
            if (!Same(task.CreatedByLdapUid, Uid)) return Denied("Only the task owner can delete milestones");

            _db.TaskMilestones.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}