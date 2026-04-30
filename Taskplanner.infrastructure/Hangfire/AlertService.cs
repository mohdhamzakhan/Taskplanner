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

    public AlertService(
        ITaskRepository taskRepo,
        IEmailService emailService,
        ILdapService ldapService,
        AppDbContext db,
        ILogger<AlertService> logger)
    {
        _taskRepo = taskRepo;
        _emailService = emailService;
        _ldapService = ldapService;
        _db = db;
        _logger = logger;
    }

    // ── Hangfire Jobs ──────────────────────────────────────────

    public async Task SendDueTodayAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running due-today alerts");
        var tasks = await _taskRepo.GetTasksDueSoonAsync(0);
        foreach (var task in tasks)
            await SendAlertAsync(task, "DueToday",
                $"⏰ Task Due Today: {task.Title}",
                BuildEmailBody(task, "is due <strong>today</strong>", "#f97316"));
    }

    public async Task SendDeadlineAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running deadline alerts (3 days ahead)");
        var tasks = await _taskRepo.GetTasksDueSoonAsync(3);
        foreach (var task in tasks)
            await SendAlertAsync(task, "DueSoon",
                $"📅 Task Due in 3 Days: {task.Title}",
                BuildEmailBody(task, "is due in <strong>3 days</strong>", "#3b82f6"));
    }

    public async Task SendOverdueAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running overdue alerts");
        var tasks = await _taskRepo.GetOverdueTasksAsync();
        foreach (var task in tasks)
            await SendAlertAsync(task, "Overdue",
                $"🚨 Overdue Task: {task.Title}",
                BuildEmailBody(task, "is <strong>overdue</strong>", "#ef4444"));
    }

    public async Task SendFollowUpAlertsAsync()
    {
        _logger.LogInformation("[Hangfire] Running follow-up date alerts");
        var today = DateTime.Now.Date;

        // Get all tasks whose follow-up date is today
        var allTasks = await _taskRepo.GetTasksDueSoonAsync(30); // broader fetch
        var followUpTasks = allTasks
            .Where(t => t.FollowUpDate.HasValue
                     && t.FollowUpDate.Value.Date == today
                     && t.Status != core.Enums.TaskStatus.Completed
                     && t.Status != core.Enums.TaskStatus.Cancelled)
            .ToList();

        _logger.LogInformation("[Hangfire] {Count} follow-up reminders to send", followUpTasks.Count);

        foreach (var task in followUpTasks)
            await SendAlertAsync(task, "FollowUp",
                $"🔔 Follow-up Reminder: {task.Title}",
                BuildEmailBody(task, "has a <strong>follow-up scheduled for today</strong>", "#8b5cf6"));
    }

    // ── Core send logic ────────────────────────────────────────

    private async Task SendAlertAsync(
        PlannerTask task, string alertType, string subject, string htmlBody)
    {
        var email = await ResolveEmailAsync(task);
        if (string.IsNullOrEmpty(email))
        {
            _logger.LogWarning("[Alert] No email found for task {TaskId} assignee — skipping", task.TaskId);
            return;
        }

        // Also alert the creator if different from assignee
        var recipientUid = task.AssigneeLdapUid ?? task.CreatedByLdapUid;

        var alert = new TaskAlert
        {
            TaskId = task.TaskId,
            AlertType = alertType,
            SentToLdapUid = recipientUid,
            SentToEmail = email,
            SentAt = DateTime.Now
        };

        try
        {
            await _emailService.SendEmailAsync(email, subject, htmlBody);
            alert.IsSuccess = true;
            _logger.LogInformation("[Alert] {Type} sent to {Email} for task: {Title}",
                alertType, email, task.Title);
        }
        catch (Exception ex)
        {
            alert.IsSuccess = false;
            alert.ErrorMessage = ex.Message;
            _logger.LogError(ex, "[Alert] Failed to send {Type} to {Email}", alertType, email);
        }

        _db.TaskAlerts.Add(alert);
        await _db.SaveChangesAsync();
    }

    private async Task<string?> ResolveEmailAsync(PlannerTask task)
    {
        // "Others" have no LDAP entry — no email
        if (task.IsOtherAssignee) return null;

        var uid = task.AssigneeLdapUid ?? task.CreatedByLdapUid;
        if (string.IsNullOrEmpty(uid)) return null;

        var user = await _ldapService.GetUserByUidAsync(uid);
        return user?.Email;
    }

    // ── Email HTML template ────────────────────────────────────

    private static string BuildEmailBody(PlannerTask task, string statusPhrase, string accentColor)
    {
        var assigneeName = task.IsOtherAssignee
            ? (task.AssigneeOtherName ?? "Team Member")
            : (task.AssigneeName ?? "Team Member");

        var followUpRow = task.FollowUpDate.HasValue
            ? $"<tr><td style='padding:6px 0;color:#64748b;font-size:13px;'>Follow-up Date</td><td style='padding:6px 0;font-size:13px;font-weight:600;'>{task.FollowUpDate.Value:dd MMM yyyy}</td></tr>"
            : "";

        var departmentRow = !string.IsNullOrEmpty(task.Department)
            ? $"<tr><td style='padding:6px 0;color:#64748b;font-size:13px;'>Department</td><td style='padding:6px 0;font-size:13px;'>{task.Department}</td></tr>"
            : "";

        return $"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"></head>
            <body style="margin:0;padding:0;background:#f8fafc;font-family:Inter,Arial,sans-serif;">
              <div style="max-width:560px;margin:32px auto;background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 1px 4px rgba(0,0,0,0.08);">

                <!-- Header -->
                <div style="background:{accentColor};padding:24px 32px;">
                  <p style="margin:0;color:rgba(255,255,255,0.85);font-size:12px;text-transform:uppercase;letter-spacing:1px;">Task Planner Alert</p>
                  <h1 style="margin:8px 0 0;color:#ffffff;font-size:20px;font-weight:700;">{task.Title}</h1>
                </div>

                <!-- Body -->
                <div style="padding:28px 32px;">
                  <p style="margin:0 0 20px;color:#334155;font-size:15px;">
                    Hi <strong>{assigneeName}</strong>, this task {statusPhrase}.
                  </p>

                  <!-- Task details table -->
                  <table style="width:100%;border-collapse:collapse;margin-bottom:20px;">
                    <tr>
                      <td style="padding:6px 0;color:#64748b;font-size:13px;width:130px;">Priority</td>
                      <td style="padding:6px 0;font-size:13px;font-weight:600;">{task.Priority}</td>
                    </tr>
                    <tr>
                      <td style="padding:6px 0;color:#64748b;font-size:13px;">Status</td>
                      <td style="padding:6px 0;font-size:13px;">{task.Status}</td>
                    </tr>
                    <tr>
                      <td style="padding:6px 0;color:#64748b;font-size:13px;">Start Date</td>
                      <td style="padding:6px 0;font-size:13px;">{task.StartDate:dd MMM yyyy}</td>
                    </tr>
                    {followUpRow}
                    <tr>
                      <td style="padding:6px 0;color:#64748b;font-size:13px;">Deadline</td>
                      <td style="padding:6px 0;font-size:13px;font-weight:600;color:{accentColor};">{task.Deadline:dd MMM yyyy}</td>
                    </tr>
                    {departmentRow}
                    <tr>
                      <td style="padding:6px 0;color:#64748b;font-size:13px;">Created By</td>
                      <td style="padding:6px 0;font-size:13px;">{task.CreatedByName}</td>
                    </tr>
                  </table>

                  {(string.IsNullOrEmpty(task.Description) ? "" : $@"
                  <div style='background:#f8fafc;border-radius:8px;padding:14px 16px;margin-bottom:20px;'>
                    <p style='margin:0;color:#475569;font-size:13px;line-height:1.6;'>{task.Description}</p>
                  </div>")}

                  <!-- CTA Button -->
                  <a href='http://localhost:3000/tasks/{task.TaskId}'
                     style='display:inline-block;background:{accentColor};color:#ffffff;text-decoration:none;padding:12px 24px;border-radius:8px;font-size:14px;font-weight:600;'>
                    View Task →
                  </a>
                </div>

                <!-- Footer -->
                <div style="padding:16px 32px;border-top:1px solid #e2e8f0;background:#f8fafc;">
                  <p style="margin:0;color:#94a3b8;font-size:12px;">
                    This is an automated notification from Task Planner.
                    You are receiving this because you are assigned to or watching this task.
                  </p>
                </div>

              </div>
            </body>
            </html>
            """;
    }
}