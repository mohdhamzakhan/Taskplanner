using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Interfaces;

namespace Taskplanner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService) => _taskService = taskService;

    private string CurrentUid => User.FindFirstValue("uid") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string CurrentName => User.FindFirstValue("displayName") ?? User.FindFirstValue(ClaimTypes.Name) ?? "";

    // GET /api/tasks
    [HttpGet]
    public async Task<ActionResult<TaskListDto>> GetTasks([FromQuery] TaskFilterDto filter)
    {
        var result = await _taskService.GetTasksAsync(filter, CurrentUid);
        return Ok(result);
    }

    // GET /api/tasks/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskDto>> GetTask(Guid id)
    {
        var task = await _taskService.GetTaskAsync(id, CurrentUid);
        return task == null ? NotFound() : Ok(task);
    }

    // POST /api/tasks
    [HttpPost]
    public async Task<ActionResult<TaskDto>> CreateTask([FromBody] CreateTaskDto dto)
    {
        var task = await _taskService.CreateTaskAsync(dto, CurrentUid, CurrentName);
        return CreatedAtAction(nameof(GetTask), new { id = task.TaskId }, task);
    }

    // PUT /api/tasks/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskDto>> UpdateTask(Guid id, [FromBody] UpdateTaskDto dto)
    {
        try
        {
            var task = await _taskService.UpdateTaskAsync(id, dto, CurrentUid, CurrentName);
            return Ok(task);
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    // DELETE /api/tasks/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTask(Guid id)
    {
        try
        {
            await _taskService.DeleteTaskAsync(id, CurrentUid);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    // POST /api/tasks/{id}/delegate
    [HttpPost("{id:guid}/delegate")]
    public async Task<ActionResult<TaskDto>> DelegateTask(Guid id, [FromBody] DelegateTaskDto dto)
    {
        try
        {
            var task = await _taskService.DelegateTaskAsync(id, dto, CurrentUid, CurrentName);
            return Ok(task);
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }
    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new { message = "Comment is empty" });
        try
        {
            return Ok(await _taskService.AddCommentAsync(id, dto, CurrentUid, CurrentName));
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
    }
    // GET /api/tasks/dashboard
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboardStats(
     [FromQuery] string? assigneeLdapUid = null,
     [FromQuery] string? department = null)
    {
        var uid = string.IsNullOrWhiteSpace(assigneeLdapUid) ? CurrentUid : assigneeLdapUid;
        return Ok(await _taskService.GetDashboardStatsAsync(uid, department));
    }
    [HttpPost("{id:guid}/watchers")]
    public async Task<IActionResult> AddWatcher(
    Guid id,
    [FromBody] AddWatcherDto dto)
    {
        await _taskService.AddWatcherAsync(
            id,
            dto,
            CurrentUid,
            CurrentName);

        return Ok();
    }

    [HttpDelete("{id:guid}/watchers/{watcherUid}")]
    public async Task<IActionResult> RemoveWatcher(
        Guid id,
        string watcherUid)
    {
        await _taskService.RemoveWatcherAsync(
            id,
            watcherUid,
            CurrentUid);

        return NoContent();
    }

    [HttpGet("watching")]
    public async Task<ActionResult<List<TaskDto>>> GetWatchingTasks()
    {
        var tasks =
            await _taskService.GetWatchingTasksAsync(
                CurrentUid);

        return Ok(tasks);
    }
}