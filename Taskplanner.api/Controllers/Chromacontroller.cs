using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Services;

namespace Taskplanner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChromaController : ControllerBase
{
    private readonly IChromaService _chroma;
    private readonly ITaskRepository _taskRepo;
    private readonly IHubContext<AiSuggestionHub> _hub;
    private readonly IServiceScopeFactory _scopeFactory;
    public ChromaController(IChromaService chroma, ITaskRepository taskRepo, IHubContext<AiSuggestionHub> hub, IServiceScopeFactory scopeFactory)
    {
        _chroma = chroma;
        _taskRepo = taskRepo;
        _hub = hub;
        _scopeFactory = scopeFactory;
    }

    private string CurrentUid => User.FindFirstValue("uid")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string CurrentName => User.FindFirstValue("displayName")
        ?? User.FindFirstValue(ClaimTypes.Name) ?? "";

    // POST /api/chroma/register
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterChromaCollectionDto dto)
    {
        await _chroma.RegisterCollectionAsync(CurrentUid, dto);
        return Ok(new { message = "Collection registered successfully" });
    }

    // GET /api/chroma/collection
    [HttpGet("collection")]
    public async Task<IActionResult> GetMyCollection()
    {
        var col = await _chroma.GetCollectionAsync(CurrentUid);
        if (col == null)
            return NotFound(new { message = "No collection registered for your account" });

        return Ok(new ChromaCollectionDto
        {
            Id = col.Id,
            CollectionId = col.CollectionId,
            CollectionName = col.CollectionName,
            LastSyncedAt = col.LastSyncedAt
        });
    }

    // GET /api/chroma/suggestions
    [HttpGet("suggestions")]
    public async Task<ActionResult<List<AiTaskSuggestionDto>>> GetSuggestions()
        => Ok(await _chroma.GetAiTaskSuggestionsAsync(CurrentUid));

    // POST /api/chroma/suggestions/accept
    [HttpPost("suggestions/accept")]
    public async Task<ActionResult<TaskDto>> AcceptSuggestion([FromBody] AcceptSuggestionDto dto)
    {
        // Dedup check — prevent creating the same task twice from the same doc
        if (!string.IsNullOrEmpty(dto.SourceDocumentId))
        {
            var exists = await _taskRepo.ExistsByChromaDocumentIdAsync(dto.SourceDocumentId);
            if (exists)
                return Conflict(new { message = "A task from this document already exists" });
        }

        var task = new Core.Entities.PlannerTask
        {
            Title = dto.Title,
            Description = dto.Description,
            StartDate = DateTime.Now,
            FollowUpDate = dto.FollowUpDate,
            Deadline = dto.Deadline ?? DateTime.Now.AddDays(7),
            Priority = Enum.TryParse<core.Enums.TaskPriority>(dto.Priority, out var p)
                ? p : core.Enums.TaskPriority.Medium,
            Department = dto.Department,
            CreatedByLdapUid = CurrentUid,
            CreatedByName = CurrentName,
            AssigneeLdapUid = dto.AssigneeLdapUid,
            AssigneeName = dto.AssigneeName,
            IsOtherAssignee = false,
            ChromaDocumentId = dto.SourceDocumentId,
            IsAiGenerated = true,
            Status = core.Enums.TaskStatus.Pending
        };

        var created = await _taskRepo.CreateAsync(task);
        return Ok(TaskService.MapToDto(created));
    }

    // GET /api/chroma/collections  (admin — all users)
    [HttpGet("collections")]
    public async Task<ActionResult<List<ChromaCollectionDto>>> ListAll()
        => Ok(await _chroma.ListAllCollectionsAsync());

    [HttpPost("scan-live")]
    public IActionResult ScanLive([FromBody] ScanRequestDto? dto)
    {
        var uid = CurrentUid;

        _ = Task.Run(async () =>
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IChromaService>();
            var hub = scope.ServiceProvider.GetRequiredService<IHubContext<AiSuggestionHub>>();

            try
            {
                await service.ProcessLiveAsync(uid, dto?.Days);
            }
            catch (Exception ex)
            {
                // Make sure the frontend knows it died instead of hanging forever
                await hub.Clients.Group(uid).SendAsync("ScanError", new { message = ex.Message });
            }
        });

        return Ok();
    }

}

public class AcceptSuggestionDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Priority { get; set; }
    public string? Department { get; set; }
    public string? SourceDocumentId { get; set; }
    public DateTime? Deadline { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public string? AssigneeLdapUid { get; set; }
    public string? AssigneeName { get; set; }
}
public class ScanRequestDto
{
    public int? Days { get; set; }
}