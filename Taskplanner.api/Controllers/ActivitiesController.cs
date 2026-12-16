using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;
using Taskplanner.Infrastructure.Hangfire;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.API.Controllers;

public record NewActivity(string Title, string Frequency, DateTime FirstDueDate,
    string AssigneeLdapUid, string AssigneeName,
    string? Department, string? Category, int? FollowUpDaysBefore, string? Priority,
    int? IntervalCount, string? IntervalUnit, string? Months, List<WatcherRef>? Watchers);

[ApiController]
[Authorize]
[Route("api/activities")]
public class ActivitiesController : ControllerBase
{
    private static readonly string[] Frequencies =
        { "Monthly", "BiMonthly", "Quarterly", "HalfYearly", "Yearly", "Custom", "SelectedMonths" };
    private readonly AppDbContext _db;
    public ActivitiesController(AppDbContext db) => _db = db;

    private string Uid => User.FindFirstValue("uid") ?? "";

    [HttpGet]
    public async Task<IActionResult> Year([FromQuery] int year)
    {
        if (year < 2000 || year > 2100) return BadRequest();
        var activities = await _db.RecurringActivities
            .Where(a => a.CreatedByLdapUid == Uid || a.AssigneeLdapUid == Uid)
            .OrderBy(a => a.Title).ToListAsync();

        var rows = new List<object>();
        foreach (var a in activities)
        {
            var tasks = await _db.Tasks.AsNoTracking()
                .Where(t => t.RecurringActivityId == a.ActivityId).ToListAsync();

            var cells = a.DueDatesUpTo(new DateTime(year, 12, 31))
                .Where(d => d.Year == year)
                .Select(d =>
                {
                    var t = tasks.FirstOrDefault(x => x.RecurringDueDate == d);
                    var status =
                        t == null ? (d < DateTime.Today || !a.IsActive ? "NotCreated" : "Planned")
                        : t.Status is TaskStatus.Completed or TaskStatus.Cancelled ? t.Status.ToString()
                        : t.Deadline.Date < DateTime.Today ? "Overdue"
                        : t.Status.ToString();
                    return new { date = d, status, taskId = t?.TaskId };
                }).ToList();

            rows.Add(new
            {
                a.ActivityId,
                a.Title,
                a.Frequency,
                a.AssigneeLdapUid,
                a.AssigneeName,
                a.IsActive,
                a.Priority,
                a.Department,
                a.Category,
                a.FollowUpDaysBefore,
                a.IntervalCount,
                a.IntervalUnit,
                a.Months,
                Watchers = a.WatcherList(),
                canStop = a.CreatedByLdapUid == Uid,
                cells
            });
        }
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Add(NewActivity dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrEmpty(dto.AssigneeLdapUid)
            || !Frequencies.Contains(dto.Frequency) || dto.FirstDueDate.Year < 2000)
            return BadRequest(new { message = "Fill in title, frequency, first due date and assignee" });

        string? months = null;
        if (dto.Frequency == "Custom")
        {
            var max = dto.IntervalUnit == "Weeks" ? 52 : 24;
            if (dto.IntervalUnit is not ("Weeks" or "Months") || dto.IntervalCount is null or < 1
                || dto.IntervalCount > max)
                return BadRequest(new { message = $"Custom schedule: choose weeks or months and a number from 1 to {max}" });
        }
        else if (dto.Frequency == "SelectedMonths")
        {
            var picked = (dto.Months ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x, out var n) ? n : 0).Distinct().OrderBy(n => n).ToList();
            if (picked.Count == 0 || picked.Any(n => n is < 1 or > 12))
                return BadRequest(new { message = "Pick at least one month" });
            months = string.Join(",", picked);
        }

        var watchers = (dto.Watchers ?? new List<WatcherRef>())
            .Where(w => !string.IsNullOrWhiteSpace(w.Uid))
            .GroupBy(w => w.Uid.ToLower()).Select(g => g.First()).Take(20).ToList();

        var priority = string.IsNullOrEmpty(dto.Priority) ? "Medium" : dto.Priority;
        if (!new[] { "Low", "Medium", "High", "Critical" }.Contains(priority))
            return BadRequest(new { message = "Unknown priority" });

        if (dto.FollowUpDaysBefore is < 0 or > 365)
            return BadRequest(new { message = "Follow-up days must be between 0 and 365" });

        _db.RecurringActivities.Add(new RecurringActivity
        {
            Title = dto.Title.Trim(),
            Frequency = dto.Frequency,
            FirstDueDate = dto.FirstDueDate.Date,
            AssigneeLdapUid = dto.AssigneeLdapUid,
            AssigneeName = dto.AssigneeName,
            Priority = priority,
            IntervalCount = dto.Frequency == "Custom" ? dto.IntervalCount : null,
            IntervalUnit = dto.Frequency == "Custom" ? dto.IntervalUnit : null,
            Months = months,
            Watchers = watchers.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(watchers),
            Department = string.IsNullOrWhiteSpace(dto.Department) ? null : dto.Department,
            Category = string.IsNullOrWhiteSpace(dto.Category) ? null : dto.Category.Trim(),
            FollowUpDaysBefore = dto.FollowUpDaysBefore,
            CreatedByLdapUid = Uid,
            CreatedByName = User.FindFirstValue("displayName") ?? Uid
        });
        await _db.SaveChangesAsync();
        await new RecurringTaskJob(_db).RunAsync();
        return Ok();
    }

    // Create one occurrence's task now instead of waiting for the daily job
    [HttpPost("{id:guid}/create")]
    public async Task<IActionResult> CreateNow(Guid id, [FromQuery] DateTime dueDate)
    {
        var a = await _db.RecurringActivities.FirstOrDefaultAsync(x => x.ActivityId == id);
        if (a == null) return NotFound();
        if (a.CreatedByLdapUid != Uid && a.AssigneeLdapUid != Uid)
            return StatusCode(403, new { message = "Only the creator or assignee can do this" });

        var created = await new RecurringTaskJob(_db).CreateNowAsync(a, dueDate);
        return created ? Ok()
            : BadRequest(new { message = "That date isn't a due date of this activity, or its task already exists" });
    }

    [HttpPut("{id:guid}/stop")]
    public async Task<IActionResult> Stop(Guid id)
    {
        var a = await _db.RecurringActivities.FirstOrDefaultAsync(x => x.ActivityId == id);
        if (a == null) return NotFound();
        if (a.CreatedByLdapUid != Uid) return StatusCode(403, new { message = "Only the creator can stop it" });
        a.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok();
    }
}