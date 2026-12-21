using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OtelYonetim.Data.Context;

public static class DatabasePathHelper
{
    public static string GetDatabasePath()
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        Directory.CreateDirectory(baseDir);
        return Path.Combine(baseDir, "OtelYonetim.db");
    }

    public static DbContextOptions<OtelDbContext> CreateOptions(string? dbPath = null)
    {
        var path = dbPath ?? GetDatabasePath();
        return new DbContextOptionsBuilder<OtelDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;
    }
}

public class OtelDbContextFactory : IDesignTimeDbContextFactory<OtelDbContext>
{
    public OtelDbContext CreateDbContext(string[] args)
    {
        return new OtelDbContext(DatabasePathHelper.CreateOptions());
    }
}
