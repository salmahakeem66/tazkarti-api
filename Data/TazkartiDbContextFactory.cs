using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tazkarti.Api.Data;

/// <summary>Creates the database context for EF Core design-time commands without starting the web host.</summary>
public sealed class TazkartiDbContextFactory : IDesignTimeDbContextFactory<TazkartiDbContext>
{
    public TazkartiDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<TazkartiDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("TazkartiDb")
            ?? throw new InvalidOperationException("Connection string 'TazkartiDb' is missing.");

        var options = new DbContextOptionsBuilder<TazkartiDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new TazkartiDbContext(options);
    }
}
