// Put in: Taskplanner.api/Audit/AuditInterceptor.cs
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Taskplanner.Core.Entities;

namespace Taskplanner.API.Audit;

public static class AuditUser
{
    // JWT users have "uid"; Windows users are DOMAIN\name; background jobs have neither
    public static (string Uid, string? Name) From(ClaimsPrincipal? user)
    {
        var uid = user?.FindFirstValue("uid")
                  ?? user?.Identity?.Name?.Split('\\').Last();
        return string.IsNullOrEmpty(uid)
            ? ("system", "System")
            : (uid, user?.FindFirstValue("displayName") ?? uid);
    }
}

public class AuditInterceptor : SaveChangesInterceptor
{
    private static readonly string[] Hidden = { "Password", "Token", "Secret" };
    private static readonly JsonSerializerOptions Json =
        new() { Converters = { new JsonStringEnumConverter() } };

    private readonly IHttpContextAccessor _http;
    private readonly List<AuditTrail> _pending = new();

    public AuditInterceptor(IHttpContextAccessor http) => _http = http;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
    {
        if (data.Context is { } db)
            foreach (var e in Changed(db))
                Add(db, e, e.State == EntityState.Modified ? await e.GetDatabaseValuesAsync(ct) : null);
        return result;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData data, InterceptionResult<int> result)
    {
        if (data.Context is { } db)
            foreach (var e in Changed(db))
                Add(db, e, e.State == EntityState.Modified ? e.GetDatabaseValues() : null);
        return result;
    }

    public override int SavedChanges(SaveChangesCompletedEventData data, int result)
    {
        _pending.Clear();
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData data, int result, CancellationToken ct = default)
    {
        _pending.Clear();
        return ValueTask.FromResult(result);
    }

    // If the save fails, drop the audit rows so a retry doesn't duplicate them
    public override void SaveChangesFailed(DbContextErrorEventData data) => Discard(data.Context);

    public override Task SaveChangesFailedAsync(DbContextErrorEventData data, CancellationToken ct = default)
    {
        Discard(data.Context);
        return Task.CompletedTask;
    }

    private void Discard(DbContext? db)
    {
        if (db != null)
            foreach (var row in _pending) db.Entry(row).State = EntityState.Detached;
        _pending.Clear();
    }

    private static List<EntityEntry> Changed(DbContext db)
    {
        db.ChangeTracker.DetectChanges();
        return db.ChangeTracker.Entries()
            .Where(e => e.Entity is not AuditLog and not AuditTrail)
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
    }

    // Old values are read from the database, so detached Update() calls are recorded correctly
    private void Add(DbContext db, EntityEntry e, PropertyValues? stored)
    {
        var changes = new Dictionary<string, object>();
        foreach (var p in e.Properties)
        {
            var name = p.Metadata.Name;
            if (Hidden.Any(h => name.Contains(h, StringComparison.OrdinalIgnoreCase))) continue;

            object? before = e.State switch
            {
                EntityState.Added => null,
                EntityState.Modified when stored != null => stored[p.Metadata],
                _ => p.OriginalValue
            };
            object? after = e.State == EntityState.Deleted ? null : p.CurrentValue;

            if (Equals(before, after)) continue;
            changes[name] = new { old = before, @new = after };
        }
        if (changes.Count == 0) return;

        var key = e.Metadata.FindPrimaryKey();
        var (uid, userName) = AuditUser.From(_http.HttpContext?.User);

        var row = new AuditTrail
        {
            UserUid = uid,
            UserName = userName,
            EntityName = e.Metadata.ClrType.Name,
            EntityId = key == null ? null
                : string.Join(",", key.Properties.Select(k => e.Property(k.Name).CurrentValue)),
            TaskId = e.Properties.FirstOrDefault(p => p.Metadata.Name == "TaskId")?.CurrentValue?.ToString(),
            Operation = e.State.ToString(),
            Changes = JsonSerializer.Serialize(changes, Json)
        };
        _pending.Add(row);
        db.Add(row);
    }
}