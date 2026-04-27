using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Taskplanner.Infrastructure.Data;

namespace Taskplanner.Infrastructure.Data;

/// <summary>
/// Used ONLY by EF Core tooling (Add-Migration, Update-Database).
/// Not used at runtime — the real DbContext is registered in Program.cs.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        // Walk up from Infrastructure project to find appsettings.json in the API project
        var basePath = Path.Combine(Directory.GetCurrentDirectory(),
            "..", "TaskPlanner.API");

        // Fallback: if running from solution root or API project directly
        if (!Directory.Exists(basePath))
            basePath = Directory.GetCurrentDirectory();

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = config.GetConnectionString("OracleDb")
            ?? throw new InvalidOperationException(
                "Connection string 'OracleDb' not found in appsettings.json. " +
                "Make sure TaskPlanner.API/appsettings.json exists and has a valid OracleDb connection string.");

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseOracle(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}