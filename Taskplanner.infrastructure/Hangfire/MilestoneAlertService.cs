using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Taskplanner.Core.Entities;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.Infrastructure.Hangfire;

public class MilestoneAlertService
{
    // Address of your React app
    private const string AppUrl = "http://10.235.20.49:5023";

    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly ILdapService _ldap;
    private readonly ILogger<MilestoneAlertService> _logger;

    public MilestoneAlertService(AppDbContext db, IEmailService email,
        ILdapService ldap, ILogger<MilestoneAlertService> logger)
    {
        _db = db;
        _email = email;
        _ldap = ldap;
        _logger = logger;
    }

    public async Task SendDueTodayAsync()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var due = await _db.TaskMilestones
            .Where(m => m.CompletedAt == null && m.TargetDate >= today && m.TargetDate < tomorrow)
            .ToListAsync();

        // One email per task, listing all its milestones due today
        foreach (var group in due.GroupBy(m => m.TaskId))
        {
            var task = await _db.Tasks.FirstOrDefaultAsync(t => t.TaskId == group.Key);
            if (task == null || task.Status is TaskStatus.Completed or TaskStatus.Cancelled) continue;
            if (string.IsNullOrEmpty(task.AssigneeLdapUid)) continue;

            // Don't email twice if the job is run again today
            var sent = await _db.TaskAlerts.CountAsync(a => a.TaskId == task.TaskId
                && a.AlertType == "Milestone" && a.SentAt >= today && a.IsSuccess);
            if (sent > 0) continue;

            var user = await _ldap.GetUserByUidAsync(task.AssigneeLdapUid);
            if (string.IsNullOrEmpty(user?.Email))
            {
                _logger.LogWarning("No email address for {Uid}", task.AssigneeLdapUid);
                continue;
            }

            var list = string.Join("", group.Select(m => $"<li>{WebUtility.HtmlEncode(m.Title)}</li>"));
            var html = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;color:#14213d">
                  <p>Hi {WebUtility.HtmlEncode(task.AssigneeName)},</p>
                  <p>These milestones are due today for <strong>{WebUtility.HtmlEncode(task.Title)}</strong>:</p>
                  <ul>{list}</ul>
                  <p><a href="{AppUrl}/tasks/{task.TaskId}">Open the task</a></p>
                </div>
                """;

            var alert = new TaskAlert
            {
                TaskId = task.TaskId,
                AlertType = "Milestone",
                SentToLdapUid = task.AssigneeLdapUid,
                SentToEmail = user.Email,
                SentAt = DateTime.Now
            };

            try
            {
                await _email.SendEmailAsync(user.Email, $"Milestone due today: {task.Title}", html);
                alert.IsSuccess = true;
            }
            catch (Exception ex)
            {
                alert.ErrorMessage = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                _logger.LogError(ex, "Milestone email failed for {Email}", user.Email);
            }

            _db.TaskAlerts.Add(alert);
            await _db.SaveChangesAsync();
        }
    }
}