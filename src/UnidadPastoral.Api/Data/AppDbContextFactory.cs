using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UnidadPastoral.Api.Data;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL_UNPOOLED")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Set DATABASE_URL to a PostgreSQL connection string.");
        }

        connectionString = PostgresConnectionString.Normalize(connectionString);
        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseNpgsql(connectionString);

        return new AppDbContext(options.Options);
    }
}