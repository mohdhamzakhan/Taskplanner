using Hangfire;
using Hangfire.Oracle.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Data;
using System.Text;
using System.Text.Json.Serialization;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Data;
using Taskplanner.Infrastructure.Hangfire;
using Taskplanner.Infrastructure.LDAP;
using Taskplanner.Infrastructure.Repositories;
using Taskplanner.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database (Oracle + EF Core) ────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseOracle(builder.Configuration.GetConnectionString("OracleDb")));

// ── LDAP ───────────────────────────────────────────────────
builder.Services.AddScoped<ILdapService, LdapService>();

// ── JWT Auth ───────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret not configured");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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

            IssuerSigningKey =
                new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]?? "YourSuperSecretKeyHereMustBe32CharactersLong!!"))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                var path = context.HttpContext.Request.Path.Value ?? "";

                if (!string.IsNullOrWhiteSpace(accessToken) &&
                    path.Contains("/hubs/ai"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    })
    .AddNegotiate();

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



// ─────────────────────────────────────────────────────────────
var app = builder.Build();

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
app.UseAuthorization();
app.UseHangfireDashboard("/hangfire");
app.MapHub<AiSuggestionHub>("/hubs/ai").RequireAuthorization();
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

app.Run();

