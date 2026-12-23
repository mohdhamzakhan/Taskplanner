using Hangfire;
using Hangfire.Dashboard;
using Hangfire.Oracle.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Server.IIS;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Data;
using System.Net;
using System.Text;
using System.Text.Json.Serialization;
using Taskplanner.API.Audit;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;
using Taskplanner.Infrastructure.Hangfire;
using Taskplanner.Infrastructure.LDAP;
using Taskplanner.Infrastructure.Repositories;
using Taskplanner.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database (Oracle + EF Core) ────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditInterceptor>();
builder.Services.AddSingleton<AuditWriter>();
builder.Services.AddDbContext<AppDbContext>((sp, opt) =>
    opt.UseOracle(builder.Configuration.GetConnectionString("OracleDb"))
       .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));

// ── LDAP ───────────────────────────────────────────────────
builder.Services.AddScoped<ILdapService, LdapService>();

// ── JWT Auth ───────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret not configured");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = "TaskPlanner",
            ValidAudience = "TaskPlannerApp",

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecret))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path.Value ?? "";

                if (!string.IsNullOrWhiteSpace(accessToken) &&
                    path.StartsWith("/hubs/ai",
                        StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ── App Services ───────────────────────────────────────────
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IChromaService, ChromaService>();
builder.Services.AddScoped<JwtService>();

// ── HTTP Clients (ChromaDB + Ollama) ───────────────────────
builder.Services.AddHttpClient("chroma");
builder.Services.AddHttpClient("ollama");

// ── Hangfire (Oracle storage) ──────────────────────────────
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseStorage(new OracleStorage(
        builder.Configuration.GetConnectionString("OracleDb"),
        new OracleStorageOptions
        {
            TransactionIsolationLevel = IsolationLevel.ReadCommitted,
            QueuePollInterval = TimeSpan.FromSeconds(15),
            JobExpirationCheckInterval = TimeSpan.FromHours(1),
            CountersAggregateInterval = TimeSpan.FromMinutes(5),
            PrepareSchemaIfNecessary = false,
            DashboardJobListLimit = 50000,
            TransactionTimeout = TimeSpan.FromMinutes(1),
            SchemaName = "TESTEQPQP"
        })));
builder.Services.AddHangfireServer();

// ── CORS ─────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("TaskPlannerCors", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// ── SignalR ───────────────────────────────────────────────────
builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();
//builder.Services.AddSingleton<IUserIdProvider, NameIdentifierUserIdProvider>();
builder.Services.AddSignalR();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters
            .Add(new JsonStringEnumConverter());
    });

// ── Swagger ────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Task Planner API",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter Bearer token"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.Configure<IISServerOptions>(o => o.AutomaticAuthentication = false);

// ─────────────────────────────────────────────────────────────
var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(
            ex,
            "API exception. Path: {Path}, User: {User}",
            context.Request.Path,
            context.User.Identity?.Name);

        throw;
    }
});

// ── Auto-migrate Oracle DB ────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("TaskPlannerCors");
app.UseAuthentication();
// Log every change request made by a signed-in user, including refused ones
app.Use(async (context, next) =>
{
    var method = context.Request.Method;
    var path = context.Request.Path;
    var track = (HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsDelete(method))
                && path.StartsWithSegments("/api")
                && !path.StartsWithSegments("/api/auth");
    var failed = true;
    try
    {
        await next();
        failed = false;
    }
    finally
    {
        if (track && context.User.Identity?.IsAuthenticated == true)
        {
            var (uid, name) = AuditUser.From(context.User);
            await context.RequestServices.GetRequiredService<AuditWriter>()
                .WriteAsync(context, method, uid, name, failed ? 500 : context.Response.StatusCode);
        }
    }
});
app.UseAuthorization();
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireIpFilter("10.235.21.11") }   // your PC's IPv4 from ipconfig
});
app.MapHub<AiSuggestionHub>("/hubs/ai")
   .RequireAuthorization(new AuthorizeAttribute
   {
       AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme
   });
app.MapControllers();

// ── Register Recurring Jobs ───────────────────────────────
RecurringJob.AddOrUpdate<IAlertService>(
    "deadline-3-days",
    svc => svc.SendDeadlineAlertsAsync(),
    "0 8 * * *");  // 8:00 AM daily

RecurringJob.AddOrUpdate<IAlertService>(
    "due-today",
    svc => svc.SendDueTodayAlertsAsync(),
    "0 7 * * *");  // 7:00 AM daily

RecurringJob.AddOrUpdate<IAlertService>(
    "overdue-check",
    svc => svc.SendOverdueAlertsAsync(),
    "0 9 * * *");  // 9:00 AM daily
RecurringJob.AddOrUpdate<Taskplanner.Infrastructure.Hangfire.MilestoneAlertService>(
    "milestone-due-today",
    job => job.SendDueTodayAsync(),
    "0 8 * * *",
    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });
RecurringJob.AddOrUpdate<Taskplanner.Infrastructure.Hangfire.RecurringTaskJob>(
    "create-recurring-tasks",
    job => job.RunAsync(),
    "0 6 * * *",
    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });

app.Run();

public class HangfireWindowsFilter : IDashboardAsyncAuthorizationFilter
{
    private readonly HashSet<string> _admins;
    public HangfireWindowsFilter(params string[] admins) =>
        _admins = new(admins, StringComparer.OrdinalIgnoreCase);

    public async Task<bool> AuthorizeAsync(DashboardContext context)
    {
        var http = context.GetHttpContext();
        var result = await http.AuthenticateAsync(NegotiateDefaults.AuthenticationScheme);

        if (!result.Succeeded)
        {
            await http.ChallengeAsync(IISServerDefaults.AuthenticationScheme);
            return false;
        }

        // DOMAIN\username becomes just username
        var name = (result.Principal?.Identity?.Name ?? "").Split('\\').Last();
        return _admins.Contains(name);
    }
}
public class HangfireIpFilter : IDashboardAuthorizationFilter
{
    private readonly HashSet<string> _allowed;
    public HangfireIpFilter(params string[] allowed) => _allowed = new(allowed);

    public bool Authorize(DashboardContext context)
    {
        var ip = context.GetHttpContext().Connection.RemoteIpAddress;
        if (ip == null) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return _allowed.Contains(ip.ToString());
    }
}