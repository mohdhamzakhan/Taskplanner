
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.EntityFrameworkCore;
using Taskplanner.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Oracle database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseOracle(
        builder.Configuration.GetConnectionString("OracleDb")));

// Windows Integrated Authentication
builder.Services
    .AddAuthentication(NegotiateDefaults.AuthenticationScheme)
    .AddNegotiate();

builder.Services.AddAuthorization();

builder.Services.AddControllers();

// Kestrel must listen directly, not through IIS.
builder.WebHost.UseUrls("http://0.0.0.0:5024");

var app = builder.Build();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();