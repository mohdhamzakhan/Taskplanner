using System.Net;
using System.Text;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;
using TaskStatus = Taskplanner.core.Enums.TaskStatus;

namespace Taskplanner.API.Controllers;

[ApiController]
[Route("api/today")]
[Authorize(AuthenticationSchemes = NegotiateDefaults.AuthenticationScheme)]
public class TodayController : ControllerBase
{
    // Address of your React app
    private const string AppUrl = "http://10.235.20.49:5023";

    private readonly AppDbContext _db;
    public TodayController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        // Windows gives DOMAIN\username; tasks store only the username
        var uid = (User.Identity?.Name ?? "").Split('\\').Last().ToLower();
        if (uid.Length == 0) return Unauthorized();

        var tasks = await _db.Tasks
            .AsNoTracking()
            .Where(t => t.AssigneeLdapUid != null && t.AssigneeLdapUid.ToLower() == uid)
            .Where(t => t.Status == TaskStatus.Pending
                     || t.Status == TaskStatus.InProgress
                     || t.Status == TaskStatus.Delegated
                     || t.Status == TaskStatus.Overdue)
            .OrderBy(t => t.Deadline)
            .ToListAsync();

        if (tasks.Count == 0) return NoContent();

        return Content(Render(tasks), "text/html", Encoding.UTF8);
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    private static string Render(List<PlannerTask> tasks)
    {
        var today = DateTime.Today;
        var overdue = tasks.Where(t => t.Deadline.Date < today).ToList();
        var dueToday = tasks.Where(t => t.Deadline.Date == today).ToList();
        var later = tasks.Where(t => t.Deadline.Date > today).ToList();

        var name = E(tasks[0].AssigneeName);
        var noun = tasks.Count == 1 ? "task" : "tasks";

        var body = new StringBuilder();
        Section(body, "Overdue", "late", overdue);
        Section(body, "Due today", "now", dueToday);
        Section(body, "Coming up", "next", later);

        return $$"""
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Your tasks for {{today:dd MMM}}</title>
<link href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:wght@600;800&family=Source+Sans+3:wght@400;600&display=swap" rel="stylesheet">
<style>
:root{color-scheme:light dark;--bg:#e8eef5;--card:#fff;--ink:#14213d;--soft:#52607a;--late:#b3261e;--now:#995200;--next:#1d4ed8}
@media(prefers-color-scheme:dark){:root{--bg:#101a2e;--card:#1a2740;--ink:#eef3fb;--soft:#a9b6cf;--late:#ff8a80;--now:#ffc266;--next:#8fb4ff}}
*{box-sizing:border-box;margin:0}
body{background:var(--bg);color:var(--ink);font:17px/1.5 'Source Sans 3','Segoe UI',sans-serif;padding:48px 20px}
main{max-width:720px;margin:auto}
h1,h2,.day{font-family:'Bricolage Grotesque','Segoe UI',sans-serif}
h1{font-size:clamp(34px,6vw,54px);line-height:1.05;font-weight:800;letter-spacing:-.02em}
header p{color:var(--soft);margin-top:12px;font-size:19px}
h2{font-size:22px;margin:40px 0 14px}
.late{--tone:var(--late)}.now{--tone:var(--now)}.next{--tone:var(--next)}
h2{color:var(--tone)}
a.task{display:flex;gap:18px;background:var(--card);color:inherit;text-decoration:none;margin-bottom:10px;border-radius:4px 14px 14px 4px;border-left:6px solid var(--tone);padding:16px 18px}
a.task:hover,a.task:focus-visible{outline:2px solid var(--tone)}
.date{min-width:52px;text-align:center;color:var(--tone);line-height:1}
.day{display:block;font-size:32px;font-weight:800}
.title{font-weight:600;font-size:19px;overflow-wrap:anywhere}
.meta{color:var(--soft);font-size:15px;margin-top:4px}
footer{margin-top:36px}
footer a{color:var(--next);font-weight:600}
</style>
</head>
<body>
<main>
<header>
<h1>{{today:dddd, d MMMM}}</h1>
<p>{{name}}, you have {{tasks.Count}} open {{noun}}. {{overdue.Count}} overdue, {{dueToday.Count}} due today.</p>
</header>
{{body}}
<footer><a href="{{AppUrl}}/tasks">Open Task Planner</a></footer>
</main>
</body>
</html>
""";
    }

    private static void Section(StringBuilder html, string heading, string tone, List<PlannerTask> tasks)
    {
        if (tasks.Count == 0) return;

        html.Append($"<section class=\"{tone}\"><h2>{heading} ({tasks.Count})</h2>");
        foreach (var t in tasks)
        {
            var status = t.Status == TaskStatus.InProgress ? "In progress" : t.Status.ToString();
            html.Append($"""
<a class="task" href="{AppUrl}/tasks/{t.TaskId}">
<div class="date"><span class="day">{t.Deadline:dd}</span>{t.Deadline:MMM}</div>
<div>
<div class="title">{E(t.Title)}</div>
<div class="meta">{status}, {t.Priority} priority, from {E(t.CreatedByName)}</div>
</div>
</a>
""");
        }
        html.Append("</section>");
    }
}