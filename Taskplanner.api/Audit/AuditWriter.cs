// Put in: Taskplanner.api/Audit/AuditWriter.cs
using Taskplanner.Core.Entities;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.API.Audit;

// Writes activity rows in its own scope. A logging failure never breaks the request.
public class AuditWriter
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<AuditWriter> _logger;

    public AuditWriter(IServiceScopeFactory scopes, ILogger<AuditWriter> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    public async Task WriteAsync(HttpContext http, string action, string uid, string? name, int status)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditLogs.Add(new AuditLog
            {
                UserUid = Cut(uid, 100)!,
                UserName = Cut(name, 200),
                Action = action,
                Path = Cut(http.Request.Path.Value, 500),
                StatusCode = status,
                IpAddress = http.Connection.RemoteIpAddress?.ToString()
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not write audit log");
        }
    }

    private static string? Cut(string? s, int max) => s?.Length > max ? s[..max] : s;
}