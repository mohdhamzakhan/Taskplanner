using Microsoft.Extensions.Logging;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.Infrastructure.Hangfire;

public class AlertService : IAlertService
{
    private readonly ITaskRepository _taskRepo;
    private readonly IEmailService _emailService;
    private readonly ILdapService _ldapService;
    private readonly AppDbContext _db;
    private readonly ILogger<AlertService> _logger;

    public AlertService(ITaskRepository taskRepo, IEmailService emailService,
        ILdapService ldapService, AppDbContext db, ILogger<AlertService> logger)
    {
        _taskRepo = taskRepo;
        _emailService = emailService;
        _ldapService = ldapService;
        _db = db;
        _logger = logger;
    }

    public async Task SendDeadlineAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running deadline alerts (3 days ahead)");
        var tasks = await _taskRepo.GetTasksDueSoonAsync(3);

        foreach (var task in tasks)
        {
            await SendAlertForTask(task, "DueSoon",
                $"Task Due in 3 Days: {task.Title}",
                BuildEmailBody(task, "is due in 3 days"));
        }
    }

    public async Task SendDueTodayAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running due-today alerts");
        var tasks = await _taskRepo.GetTasksDueSoonAsync(0);

        foreach (var task in tasks)
        {
            await SendAlertForTask(task, "DueToday",
                $"Task Due Today: {task.Title}",
                BuildEmailBody(task, "is due TODAY"));
        }
    }

    public async Task SendOverdueAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running overdue alerts");
        var tasks = await _taskRepo.GetOverdueTasksAsync();

        foreach (var task in tasks)
        {
            await SendAlertForTask(task, "Overdue",
                $"Overdue Task: {task.Title}",
                BuildEmailBody(task, "is OVERDUE"));
        }
    }

    private async Task SendAlertForTask(PlannerTask task, string alertType, string subject, string body)
    {
        // Get email from LDAP
        var email = await GetAssigneeEmail(task);
        if (string.IsNullOrEmpty(email)) return;

        var alert = new TaskAlert
        {
            TaskId = task.TaskId,
            AlertType = alertType,
            SentToLdapUid = task.AssigneeLdapUid ?? "",
            SentToEmail = email
        };

        try
        {
            await _emailService.SendEmailAsync(email, subject, body);
            alert.IsSuccess = true;
            _logger.LogInformation("[Alert] Sent {Type} alert to {Email} for task: {Title}",
                alertType, email, task.Title);
        }
        catch (Exception ex)
        {
            alert.IsSuccess = false;
            alert.ErrorMessage = ex.Message;
            _logger.LogError(ex, "[Alert] Failed to send {Type} alert to {Email}", alertType, email);
        }

        _db.TaskAlerts.Add(alert);
        await _db.SaveChangesAsync();
    }

    private async Task<string?> GetAssigneeEmail(PlannerTask task)
    {
        if (task.IsOtherAssignee) return null; // No email for "Others"

        if (!string.IsNullOrEmpty(task.AssigneeLdapUid))
        {
            var user = await _ldapService.GetUserByUidAsync(task.AssigneeLdapUid);
            return user?.Email;
        }
        return null;
    }

    private static string BuildEmailBody(PlannerTask task, string statusPhrase) => $"""
        <html><body style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;">
          <div style="background: #f0f4ff; padding: 20px; border-radius: 8px;">
            <h2 style="color: #2563eb;">Task Planner Alert</h2>
            <p>Hi {task.AssigneeName ?? "Team Member"},</p>
            <p>The following task <strong>{statusPhrase}</strong>:</p>
            <div style="background: white; border-left: 4px solid #2563eb; padding: 16px; border-radius: 4px; margin: 16px 0;">
              <h3 style="margin: 0 0 8px;">{task.Title}</h3>
              {(task.Description != null ? $"<p style='color:#555;'>{task.Description}</p>" : "")}
              <p><strong>Deadline:</strong> {task.Deadline:dd MMM yyyy}</p>
              <p><strong>Priority:</strong> {task.Priority}</p>
              <p><strong>Status:</strong> {task.Status}</p>
            </div>
            <p>Please log in to <a href="http://localhost:3000">Task Planner</a> to take action.</p>
            <p style="color: #888; font-size: 12px;">This is an automated notification from Task Planner.</p>
          </div>
        </body></html>
        """;
}