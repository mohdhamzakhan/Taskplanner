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
                .ToList();

            var dueToday = tasks
                .Where(t => t.Deadline.Date == today)
                .ToList();

            var later = tasks
                .Where(t => t.Deadline.Date > today)
                .ToList();

            var name = E(FormatDisplayName(tasks[0].AssigneeName));

            var noun = tasks.Count == 1 ? "task" : "tasks";

            var body = new StringBuilder();

            Section(body, "Overdue", "late", overdue);
            Section(body, "Due today", "now", dueToday);
            Section(body, "Coming up", "next", later);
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

<link href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:wght@600;800&family=Source+Sans+3:wght@400;600&display=swap" rel="stylesheet">

<style>

:root {
    color-scheme: light;
    --bg: #f4f7fc;
    --surface: #ffffff;
    --ink: #17233c;
    --muted: #718096;
    --border: #e8edf5;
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
    background:
        radial-gradient(circle at 90% 0%, #e4edff 0, transparent 30%),
        var(--bg);
    color: var(--ink);
    font: 16px/1.5 'Source Sans 3', 'Segoe UI', sans-serif;
    padding: 55px 24px;
    min-height: 100vh;
}

main {
    max-width: 900px;
    margin: auto;
}

h1, h2, .day {
    font-family: 'Bricolage Grotesque', 'Segoe UI', sans-serif;
}

header {
    margin-bottom: 32px;
}

.eyebrow {
    color: var(--blue);
    font-size: 12px;
    font-weight: 800;
    letter-spacing: 1.8px;
    margin-bottom: 10px;
}

h1 {
    font-size: clamp(32px, 5vw, 46px);
    line-height: 1.15;
    font-weight: 800;
    letter-spacing: -1.5px;
}

header p {
    color: var(--muted);
    margin-top: 9px;
    font-size: 17px;
}

/* Summary cards */

.summary {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    gap: 16px;
    margin-bottom: 38px;
}

.stat {
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: 16px;
    padding: 20px;
    box-shadow: 0 4px 16px rgba(30, 50, 90, .035);
}

.stat-label {
    color: var(--muted);
    font-size: 14px;
    font-weight: 600;
}

.stat-value {
    font-family: 'Bricolage Grotesque', sans-serif;
    font-size: 32px;
    font-weight: 800;
    margin-top: 7px;
    line-height: 1.2;
}

.stat.late .stat-value { color: var(--red); }
.stat.now .stat-value { color: var(--amber); }
.stat.next .stat-value { color: var(--blue); }

/* Sections */

section {
    margin-top: 34px;
}

h2 {
    font-size: 21px;
    font-weight: 800;
    margin-bottom: 15px;
    display: flex;
    align-items: center;
    gap: 10px;
}

.late h2 { color: var(--red); }
.now h2 { color: var(--amber); }
.next h2 { color: var(--blue); }

/* Task cards */

a.task {
    display: flex;
    align-items: center;
    gap: 18px;
    background: var(--surface);
    color: inherit;
    text-decoration: none;
    margin-bottom: 12px;
    border: 1px solid var(--border);
    border-radius: 15px;
    padding: 19px 20px;
    box-shadow: 0 3px 12px rgba(30, 50, 90, .035);
    transition: transform .2s ease, box-shadow .2s ease;
}

a.task:hover {
    transform: translateY(-2px);
    box-shadow: 0 9px 24px rgba(30, 50, 90, .09);
}

.late a.task { border-left: 4px solid var(--red); }
.now a.task { border-left: 4px solid var(--amber); }
.next a.task { border-left: 4px solid var(--blue); }

.date {
    min-width: 62px;
    height: 66px;
    border-radius: 12px;
    background: #eff5ff;
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    color: var(--blue);
    line-height: 1.1;
}

.late .date {
    background: #fff1f0;
    color: var(--red);
}

.now .date {
    background: #fff7e8;
    color: var(--amber);
}

.day {
    font-size: 29px;
    font-weight: 800;
}

.date-month {
    font-size: 12px;
    font-weight: 700;
    text-transform: uppercase;
    margin-top: 4px;
}

.task-content {
    flex: 1;
    min-width: 0;
}

.task-title {
    font-size: 18px;
    font-weight: 700;
    overflow-wrap: anywhere;
}

.meta {
    color: var(--muted);
    font-size: 14px;
    margin-top: 5px;
}

.task-tags {
    display: flex;
    flex-wrap: wrap;
    gap: 7px;
    margin-top: 10px;
}

.tag {
    display: inline-block;
    padding: 4px 10px;
    border-radius: 20px;
    font-size: 12px;
    font-weight: 700;
}

.status-pending {
    background: #ecfdf3;
    color: var(--green);
}

.status-progress {
    background: #eff6ff;
    color: var(--blue);
}

.status-other {
    background: #f1f5f9;
    color: #475569;
}

.priority-high {
    background: #fff1f0;
    color: var(--red);
}

.priority-medium {
    background: #fff7e8;
    color: var(--amber);
}

.priority-low {
    background: #eff6ff;
    color: var(--blue);
}

/* Footer */

footer {
    margin-top: 38px;
    padding-top: 24px;
    border-top: 1px solid var(--border);
}

footer a {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    background: var(--blue);
    color: white;
    text-decoration: none;
    padding: 12px 22px;
    border-radius: 10px;
    font-weight: 700;
    box-shadow: 0 4px 12px rgba(37, 99, 235, .2);
    transition: background .2s;
}

footer a:hover {
    background: #1d4ed8;
}

/* Mobile */

@media(max-width:600px) {
    body {
        padding: 28px 15px;
    }

    .summary {
        gap: 9px;
    }

    .stat {
        padding: 13px 10px;
    }

    .stat-label {
        font-size: 12px;
    }

    .stat-value {
        font-size: 25px;
    }

    a.task {
        gap: 12px;
        padding: 14px 12px;
    }

    .date {
        min-width: 52px;
        height: 60px;
    }

    .task-title {
        font-size: 16px;
    }
}

</style>
</head>

<body>
<main>

<header>
    <div class="eyebrow">PERSONAL TASK OVERVIEW</div>

    <h1>Hello, {{{name}}}!</h1>

    <p>
        Here's your task overview for
        {{{today:dddd, d MMMM}}}.
    </p>
</header>

<div class="summary">
    <div class="stat late">
        <div class="stat-label">Overdue tasks</div>
        <div class="stat-value">{{{overdue.Count}}}</div>
    </div>

    <div class="stat now">
        <div class="stat-label">Due today</div>
        <div class="stat-value">{{{dueToday.Count}}}</div>
    </div>

    <div class="stat next">
        <div class="stat-label">Upcoming tasks</div>
        <div class="stat-value">{{{later.Count}}}</div>
    </div>
</div>

{{{body}}}

<footer>
    <a href="{{{AppUrl}}}/tasks">
        Open Task Planner
    </a>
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

            html.Append(
                $"<section class=\"{tone}\"><h2>{heading} ({tasks.Count})</h2>"
            );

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

                html.Append($$"""
<a class="task" href="{{AppUrl}}/tasks/{{Uri.EscapeDataString(t.TaskId.ToString())}}">

    <div class="date">
        <span class="day">{{t.Deadline:dd}}</span>
        <span class="date-month">{{t.Deadline:MMM}}</span>
    </div>

    <div class="task-content">

        <div class="task-title">{{E(t.Title)}}</div>

        <div class="meta">
            Created by {{E(t.CreatedByName)}}
        </div>

        <div class="task-tags">
            <span class="tag {{statusClass}}">
                {{E(status)}}
            </span>

            <span class="tag {{priorityClass}}">
                {{E(priority)}} priority
            </span>
        </div>

    </div>

</a>
""");
            }

            html.Append("</section>");
        }

    }
}
