using Taskplanner.Core.Entities;
using Taskplanner.Core.DTOs;

namespace Taskplanner.Core.Interfaces;

public interface ITaskRepository
{
    Task<PlannerTask?> GetByIdAsync(Guid taskId);
    Task<(List<PlannerTask> tasks, int totalCount)> GetFilteredAsync(TaskFilterDto filter, string currentUserUid);
    Task<PlannerTask> CreateAsync(PlannerTask task);
    Task<PlannerTask> UpdateAsync(PlannerTask task);
    Task DeleteAsync(Guid taskId);
    Task<List<TaskDelegation>> GetDelegationChainAsync(Guid taskId);
    Task<TaskDelegation> AddDelegationAsync(TaskDelegation delegation);
    Task<DashboardStatsDto> GetDashboardStatsAsync(string? assigneeLdapUid = null, string? department = null);
    Task<List<PlannerTask>> GetTasksDueSoonAsync(int daysAhead);
    Task<List<PlannerTask>> GetOverdueTasksAsync();
    Task<bool> ExistsByChromaDocumentIdAsync(string chromaDocumentId);
    Task<TaskComment> AddCommentAsync(TaskComment comment);
    Task<TaskWatcher> AddWatcherAsync(TaskWatcher watcher);
    Task RemoveWatcherAsync(Guid taskId, string ldapUid);
    Task<List<PlannerTask>>
GetWatchingTasksAsync(
    string currentUid);
}

public interface ILdapService
{
    Task<LdapUser?> AuthenticateAsync(string username, string password);
    Task<List<LdapUser>> GetAllUsersAsync();
    Task<LdapUser?> GetUserByUidAsync(string uid);
    Task<List<LdapUser>> SearchUsersAsync(string searchTerm);
}

public interface ITaskService
{
    Task<TaskDto> CreateTaskAsync(CreateTaskDto dto, string creatorLdapUid, string creatorName);
    Task<TaskDto?> GetTaskAsync(Guid taskId, string requestingUserUid);
    Task<TaskListDto> GetTasksAsync(TaskFilterDto filter, string requestingUserUid);
    Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto, string requestingUserUid, string requestingUserName);
    Task<TaskDto> DelegateTaskAsync(Guid taskId, DelegateTaskDto dto, string delegatingUserUid, string delegatingUserName);
    Task<DashboardStatsDto> GetDashboardStatsAsync(string? filterByAssigneeUid = null, string? department = null);
    Task DeleteTaskAsync(Guid taskId, string requestingUserUid);
    Task<TaskCommentDto> AddCommentAsync(Guid taskId, AddCommentDto dto, string authorUid, string authorName);
    Task AddWatcherAsync(
    Guid taskId,
    AddWatcherDto dto,
    string currentUid,
    string currentName);

    Task RemoveWatcherAsync(
        Guid taskId,
        string watcherUid,
        string currentUid);

    Task<List<TaskDto>> GetWatchingTasksAsync(
        string currentUid);
}

public interface IAlertService
{
    Task SendDeadlineAlertsAsync();
    Task SendDueTodayAlertsAsync();
    Task SendOverdueAlertsAsync();
    Task SendFollowUpAlertsAsync();
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlBody);
}

public interface IChromaService
{
    /// <summary>Register a user's ChromaDB collection ID</summary>
    Task RegisterCollectionAsync(string ldapUid, RegisterChromaCollectionDto dto);

    /// <summary>Get a user's registered collection</summary>
    Task<UserChromaCollection?> GetCollectionAsync(string ldapUid);

    /// <summary>Query ChromaDB for documents related to pending tasks, then use Ollama to extract task suggestions</summary>
    Task<List<AiTaskSuggestionDto>> GetAiTaskSuggestionsAsync(string ldapUid);

    /// <summary>List all registered collections (admin view)</summary>
    Task<List<ChromaCollectionDto>> ListAllCollectionsAsync();
    /// <summary>Process live AI task suggestions for a user</summary>
    Task ProcessLiveAsync(string ldapUid, int? days = null);
}