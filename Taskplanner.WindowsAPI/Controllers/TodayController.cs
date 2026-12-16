using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.WindowsAPI.Controllers
{
    [ApiController]
    [Route("api/today")]
    [Authorize(AuthenticationSchemes = NegotiateDefaults.AuthenticationScheme)]
    public class TodayController : ControllerBase
    {
        // React application URL
        private const string AppUrl = "http://10.235.20.49:5023";
        private readonly ILogger<TodayController> _logger;
        private readonly AppDbContext _db;

        public TodayController(
        AppDbContext db,
        ILogger<TodayController> logger)
        {
            _db = db;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                // Windows authentication returns DOMAIN\username
                var uid = (User.Identity?.Name ?? "")
                    .Split('\\')
                    .Last()
                    .ToLowerInvariant();

                if (string.IsNullOrWhiteSpace(uid))
                    return Unauthorized();

                var tasks = await _db.Tasks
                    .AsNoTracking()
                    .Where(t =>
                        t.AssigneeLdapUid != null &&
                        t.AssigneeLdapUid.ToLower() == uid)
                    .Where(t =>
                        t.Status == TaskStatus.Pending ||
                        t.Status == TaskStatus.InProgress ||
                        t.Status == TaskStatus.Delegated ||
                        t.Status == TaskStatus.Overdue)
                    .OrderBy(t => t.Deadline)
                    .ToListAsync();

                if (tasks.Count == 0)
                    return NoContent();

                var tomorrow = DateTime.Today.AddDays(1);

                var found = await (
                    from m in _db.TaskMilestones.AsNoTracking()
                    join t in _db.Tasks on m.TaskId equals t.TaskId
                    where t.AssigneeLdapUid != null && t.AssigneeLdapUid.ToLower() == uid
                          && m.CompletedAt == null && m.TargetDate < tomorrow
                    orderby m.TargetDate
                    select m).ToListAsync();

                // Keep only milestones on open tasks
                var milestones = found.Where(m => tasks.Any(t => t.TaskId == m.TaskId)).ToList();

                return Content(Render(tasks, milestones), "text/html", Encoding.UTF8);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading today's tasks");
                throw;
            }
        }

        private static string E(string? value)
        {
            return WebUtility.HtmlEncode(value ?? "");
        }

        private static void MilestoneSection(StringBuilder html, string heading, string tone,
        IEnumerable<TaskMilestone> items, List<PlannerTask> tasks)
        {
            var list = items.ToList();
            if (list.Count == 0) return;

            html.Append($"<section class=\"{tone}\"><h2>{heading} ({list.Count})</h2>");

            foreach (var m in list)
            {
                var task = tasks.First(t => t.TaskId == m.TaskId);
                html.Append($$"""
<a class="task" href="{{AppUrl}}/tasks/{{m.TaskId}}">
    <div class="date">
        <span class="day">{{m.TargetDate:dd}}</span>
        <span class="date-month">{{m.TargetDate:MMM}}</span>
    </div>
    <div class="task-content">
        <div class="task-title">{{E(m.Title)}}</div>
        <div class="meta">Part of {{E(task.Title)}}</div>
    </div>
</a>
""");
            }

            html.Append("</section>");
        }

        private static string Render(List<PlannerTask> tasks, List<TaskMilestone> milestones)
        {
            var today = DateTime.Today;

            var overdue = tasks
                .Where(t => t.Deadline.Date < today)
                .OrderBy(t => t.Deadline)
                .ToList();

            var dueToday = tasks
                .Where(t => t.Deadline.Date == today)
                .OrderBy(t => t.Deadline)
                .ToList();

            var later = tasks
                .Where(t => t.Deadline.Date > today)
                .OrderBy(t => t.Deadline)
                .ToList();

            var rawName = tasks.FirstOrDefault()?.AssigneeName;
            var name = string.IsNullOrWhiteSpace(rawName)
                ? "there"
                : E(FormatDisplayName(rawName));

            var body = new StringBuilder();

            Section(body, "Overdue", "late", overdue);
            Section(body, "Due today", "now", dueToday);
            Section(body, "Upcoming", "next", later);

            MilestoneSection(body, "Overdue milestones", "late",
                milestones.Where(m => m.TargetDate.Date < today), tasks);
            MilestoneSection(body, "Milestones due today", "now",
                milestones.Where(m => m.TargetDate.Date == today), tasks);

            return $$$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Your tasks for {{{today:dd MMM}}}</title>
<link href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:wght@600;800&family=Source+Sans+3:wght@400;600;700&display=swap" rel="stylesheet">

<style>
:root {
    color-scheme: light;
    --bg: #f4f7fc;
    --surface: #ffffff;
    --ink: #17233c;
    --muted: #64748b;
    --border: #e2e8f0;
    --blue: #2563eb;
    --red: #dc2626;
    --amber: #d97706;
    --green: #15803d;
}

* {
    box-sizing: border-box;
    margin: 0;
}

body {
    background: var(--bg);
    color: var(--ink);
    font: 15px/1.5 'Source Sans 3', 'Segoe UI', sans-serif;
    padding: 24px 28px;
    min-height: 100vh;
}

main {
    width: 100%;
    max-width: 1600px;
    margin: 0 auto;
}

h1, h2 {
    font-family: 'Bricolage Grotesque', 'Segoe UI', sans-serif;
}

header {
    display: flex;
    justify-content: space-between;
    align-items: flex-end;
    flex-wrap: wrap;
    gap: 16px;
    margin-bottom: 24px;
}

.eyebrow {
    color: var(--blue);
    font-size: 12px;
    font-weight: 800;
    letter-spacing: 1.5px;
    margin-bottom: 4px;
}

h1 {
    font-size: clamp(26px, 3vw, 36px);
    line-height: 1.15;
    font-weight: 800;
    letter-spacing: -0.8px;
}

header p {
    color: var(--muted);
    margin-top: 4px;
    font-size: 15px;
}

/* Summary cards */
.summary {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    gap: 16px;
    margin-bottom: 28px;
}

.stat {
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 12px;
    padding: 16px 20px;
    display: flex;
    justify-content: space-between;
    align-items: center;
}

.stat-label {
    color: var(--muted);
    font-size: 14px;
    font-weight: 600;
}

.stat-value {
    font-family: 'Bricolage Grotesque', sans-serif;
    font-size: 28px;
    font-weight: 800;
    line-height: 1;
}

.stat.late { border-left: 4px solid var(--red); }
.stat.now  { border-left: 4px solid var(--amber); }
.stat.next { border-left: 4px solid var(--blue); }

.stat.late .stat-value { color: var(--red); }
.stat.now .stat-value  { color: var(--amber); }
.stat.next .stat-value { color: var(--blue); }

/* Sections & Tables */
section {
    margin-top: 28px;
}

.section-header {
    display: flex;
    align-items: center;
    gap: 10px;
    margin-bottom: 12px;
}

h2 {
    font-size: 19px;
    font-weight: 800;
}

.count-pill {
    font-size: 12px;
    font-weight: 700;
    padding: 2px 9px;
    border-radius: 999px;
}

.late h2 { color: var(--red); }
.late .count-pill { background: #fee2e2; color: var(--red); }

.now h2 { color: var(--amber); }
.now .count-pill { background: #fef3c7; color: var(--amber); }

.next h2 { color: var(--blue); }
.next .count-pill { background: #dbeafe; color: var(--blue); }

.table-wrap {
    width: 100%;
    overflow-x: auto;
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 12px;
    box-shadow: 0 2px 8px rgba(15, 23, 42, .04);
}

.late .table-wrap { border-top: 3px solid var(--red); }
.now .table-wrap  { border-top: 3px solid var(--amber); }
.next .table-wrap { border-top: 3px solid var(--blue); }

table {
    width: 100%;
    border-collapse: collapse;
    text-align: left;
}

thead th {
    background: #f8fafc;
    color: var(--muted);
    font-size: 12px;
    font-weight: 700;
    text-transform: uppercase;
    letter-spacing: 0.6px;
    padding: 12px 16px;
    border-bottom: 1px solid var(--border);
    white-space: nowrap;
}

tbody td {
    padding: 13px 16px;
    border-bottom: 1px solid var(--border);
    vertical-align: middle;
}

tbody tr:last-child td {
    border-bottom: none;
}

tbody tr:hover {
    background: #f8fafc;
}

.task-link {
    color: var(--ink);
    font-weight: 700;
    text-decoration: none;
}

.task-link:hover {
    color: var(--blue);
    text-decoration: underline;
}

.date-cell {
    white-space: nowrap;
    font-weight: 600;
}

.late .date-cell { color: var(--red); }
.now .date-cell  { color: var(--amber); }
.next .date-cell { color: var(--blue); }

.empty-row {
    text-align: center;
    color: var(--muted);
    padding: 20px;
    font-style: italic;
}

/* Badges */
.tag {
    display: inline-block;
    padding: 3px 10px;
    border-radius: 20px;
    font-size: 12px;
    font-weight: 700;
    white-space: nowrap;
}

.status-pending  { background: #ecfdf3; color: var(--green); }
.status-progress { background: #eff6ff; color: var(--blue); }
.status-other    { background: #f1f5f9; color: #475569; }

.priority-high   { background: #fff1f0; color: var(--red); }
.priority-medium { background: #fff7e8; color: var(--amber); }
.priority-low    { background: #eff6ff; color: var(--blue); }

/* Footer */
footer {
    margin-top: 32px;
    padding-top: 20px;
    border-top: 1px solid var(--border);
}

footer a {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    background: var(--blue);
    color: #fff;
    text-decoration: none;
    padding: 10px 20px;
    border-radius: 8px;
    font-weight: 700;
    transition: background .2s;
}

footer a:hover {
    background: #1d4ed8;
}

@media (max-width: 700px) {
    body { padding: 16px 12px; }
    .summary { grid-template-columns: 1fr; gap: 10px; }
}
</style>
</head>

<body>
<main>

<header>
    <div>
        <div class="eyebrow">PERSONAL TASK OVERVIEW</div>
        <h1>Hello, {{{name}}}!</h1>
        <p>Here's your task overview for {{{today:dddd, d MMMM}}}.</p>
    </div>
</header>

<div class="summary">
    <div class="stat late">
        <span class="stat-label">Overdue</span>
        <span class="stat-value">{{{overdue.Count}}}</span>
    </div>
    <div class="stat now">
        <span class="stat-label">Due today</span>
        <span class="stat-value">{{{dueToday.Count}}}</span>
    </div>
    <div class="stat next">
        <span class="stat-label">Upcoming</span>
        <span class="stat-value">{{{later.Count}}}</span>
    </div>
</div>

{{{body}}}

<footer>
    <a href="{{{AppUrl}}}/tasks">Open Task Planner</a>
</footer>

</main>
</body>
</html>
""";
        }
        private static string FormatDisplayName(string? username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return "User";

            var name = username
                .Replace(".", " ")
                .Replace("_", " ")
                .Replace("-", " ")
                .Trim();

            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                name.ToLowerInvariant()
            );
        }

        private static void Section(
    StringBuilder html,
    string heading,
    string tone,
    List<PlannerTask> tasks)
        {
            if (tasks.Count == 0)
                return;

            html.Append($$"""
<section class="{{tone}}">
    <div class="section-header">
        <h2>{{E(heading)}}</h2>
        <span class="count-pill">{{tasks.Count}}</span>
    </div>
    <div class="table-wrap">
        <table>
            <thead>
                <tr>
                    <th style="width: 120px;">Due Date</th>
                    <th>Task</th>
                    <th style="width: 180px;">Created By</th>
                    <th style="width: 130px;">Status</th>
                    <th style="width: 140px;">Priority</th>
                </tr>
            </thead>
            <tbody>
""");

            foreach (var t in tasks)
            {
                var status = t.Status == TaskStatus.InProgress
                    ? "In progress"
                    : t.Status.ToString();

                var statusClass = t.Status switch
                {
                    TaskStatus.Pending => "status-pending",
                    TaskStatus.InProgress => "status-progress",
                    _ => "status-other"
                };

                var priority = t.Priority.ToString();

                var priorityClass = priority.ToLowerInvariant() switch
                {
                    "critical" or "high" => "priority-high",
                    "medium" => "priority-medium",
                    "low" => "priority-low",
                    _ => "status-other"
                };

                var taskUrl = $"{AppUrl}/tasks/{Uri.EscapeDataString(t.TaskId.ToString())}";

                html.Append($$"""
                <tr>
                    <td class="date-cell">{{t.Deadline:dd MMM yyyy}}</td>
                    <td>
                        <a class="task-link" href="{{taskUrl}}">{{E(t.Title)}}</a>
                    </td>
                    <td>{{E(t.CreatedByName)}}</td>
                    <td>
                        <span class="tag {{statusClass}}">{{E(status)}}</span>
                    </td>
                    <td>
                        <span class="tag {{priorityClass}}">{{E(priority)}} priority</span>
                    </td>
                </tr>
""");
            }

            html.Append("""
            </tbody>
        </table>
    </div>
</section>
""");
        }

    }
}
