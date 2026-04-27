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
    Task<DashboardStatsDto> GetDashboardStatsAsync(string? assigneeLdapUid = null);
    Task<List<PlannerTask>> GetTasksDueSoonAsync(int daysAhead);
    Task<List<PlannerTask>> GetOverdueTasksAsync();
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
    Task<TaskDto> UpdateTaskAsync(Guid taskId, UpdateTaskDto dto, string requestingUserUid);
    Task<TaskDto> DelegateTaskAsync(Guid taskId, DelegateTaskDto dto, string delegatingUserUid, string delegatingUserName);
    Task<DashboardStatsDto> GetDashboardStatsAsync(string? filterByAssigneeUid = null);
    Task DeleteTaskAsync(Guid taskId, string requestingUserUid);
}

public interface IAlertService
{
    Task SendDeadlineAlertsAsync();    // Hangfire: tasks due in 3 days
    Task SendDueTodayAlertsAsync();    // Hangfire: tasks due today
    Task SendOverdueAlertsAsync();     // Hangfire: overdue tasks
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlBody);
}