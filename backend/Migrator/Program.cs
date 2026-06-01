using CRM.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var connStr = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection is not set.");

var services = new ServiceCollection();
services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connStr));

await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();

var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

const int maxAttempts = 10;
for (var attempt = 1; attempt <= maxAttempts; attempt++)
{
    try
    {
        await db.Database.MigrateAsync();
        break;
    }
    catch (Exception ex) when (attempt < maxAttempts)
    {
        Console.WriteLine($"[Migrator] Attempt {attempt}/{maxAttempts} failed: {ex.Message}. Retrying in 3s...");
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
}

Console.WriteLine("[Migrator] All migrations applied.");
