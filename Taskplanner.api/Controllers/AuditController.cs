// Put in: Taskplanner.api/Controllers/AuditController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.API.Controllers;

// Read-only on purpose: audit records have no edit or delete endpoint
[ApiController]
[Authorize]
[Route("api/audit")]
public class AuditController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuditController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private string Uid => User.FindFirstValue("uid") ?? "";

    private bool IsAdmin => (_config.GetSection("Audit:Admins").Get<string[]>() ?? Array.Empty<string>())
        .Contains(Uid, StringComparer.OrdinalIgnoreCase);

    // Your own activity; admins can pass ?user= or leave it empty for everyone
    [HttpGet("logs")]
    public async Task<IActionResult> Logs([FromQuery] string? user, [FromQuery] int page = 1)
    {
        var query = _db.AuditLogs.AsNoTracking();
        var target = IsAdmin ? user : Uid;
        if (!string.IsNullOrEmpty(target))
        {
            var lower = target.ToLower();
            query = query.Where(a => a.UserUid.ToLower() == lower);
        }
        return Ok(await query.OrderByDescending(a => a.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * 50).Take(50).ToListAsync());
    }

    // History of one task: creator, assignee or admin
    [HttpGet("tasks/{taskId:guid}")]
    public async Task<IActionResult> TaskTrail(Guid taskId)
    {
        if (!IsAdmin)
        {
            var task = await _db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.TaskId == taskId);
            if (task == null) return NotFound();
            if (!string.Equals(task.CreatedByLdapUid, Uid, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(task.AssigneeLdapUid, Uid, StringComparison.OrdinalIgnoreCase))
                return StatusCode(403, new { message = "You can't view this history" });
        }

        var id = taskId.ToString();
        return Ok(await _db.AuditTrails.AsNoTracking()
            .Where(a => a.TaskId == id)
            .OrderByDescending(a => a.CreatedAt).ToListAsync());
    }
    // Paste INSIDE the AuditController class
    // Your own data changes; admins see everyone's. taskId shows one task's history.
    [HttpGet("trails")]
    public async Task<IActionResult> Trails([FromQuery] string? user, [FromQuery] Guid? taskId,
        [FromQuery] int page = 1)
    {
        var query = _db.AuditTrails.AsNoTracking();
        var target = IsAdmin ? user : Uid;

        if (taskId != null)
        {
            if (!IsAdmin)
            {
                var task = await _db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.TaskId == taskId);
                if (task == null) return NotFound();
                if (!string.Equals(task.CreatedByLdapUid, Uid, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(task.AssigneeLdapUid, Uid, StringComparison.OrdinalIgnoreCase))
                    return StatusCode(403, new { message = "You can't view this history" });
            }
            var id = taskId.Value.ToString();
            query = query.Where(a => a.TaskId == id);
            target = user;   // the task check above already limits access
        }

        if (!string.IsNullOrWhiteSpace(target))
        {
            var lower = target.ToLower();
            query = query.Where(a => a.UserUid.ToLower() == lower);
        }

        return Ok(await query.OrderByDescending(a => a.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * 50).Take(50).ToListAsync());
    }
}