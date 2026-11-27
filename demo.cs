#:property TargetFramework=net11.0
#:property PublishAot=false
#:package Microsoft.EntityFrameworkCore.SqlServer@11.0.0

using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__appdb")
    ?? throw new InvalidOperationException("The appdb connection string is missing. Run this demo through Aspire.");

var options = new DbContextOptionsBuilder<DemoDbContext>()
    .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
    .Options;

await using var db = new DemoDbContext(options);

var engine = await db.Database.SqlQueryRaw<EngineIdentity>(
    """
    SELECT CAST(SERVERPROPERTY('EngineEdition') AS int) AS EngineEdition,
           CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS Edition
    """).SingleAsync();

Console.WriteLine($"EngineEdition = {engine.EngineEdition}; Edition = {engine.Edition}");
if (engine.EngineEdition != 5 || engine.Edition != "SQL Azure")
{
    throw new InvalidOperationException("Expected the Azure SQL Database engine, not SQL Server.");
}

await db.Database.EnsureCreatedAsync();

if (!await db.TodoItems.AnyAsync())
{
    db.TodoItems.AddRange(
        new TodoItem { Title = "Run Azure SQL Database locally", IsComplete = true },
        new TodoItem { Title = "Create a table with EF Core", IsComplete = true },
        new TodoItem { Title = "Query the sample data", IsComplete = false });
    await db.SaveChangesAsync();
}

var items = await db.TodoItems.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
Console.WriteLine($"Queried {items.Count} todo items:");
foreach (var item in items)
{
    Console.WriteLine($"{item.Id}: {item.Title} (complete: {item.IsComplete})");
}

public sealed class DemoDbContext(DbContextOptions<DemoDbContext> options) : DbContext(options)
{
    public DbSet<TodoItem> TodoItems => Set<TodoItem>();
}

public sealed class TodoItem
{
    public int Id { get; set; }

    [MaxLength(200)]
    public required string Title { get; set; }

    public bool IsComplete { get; set; }
}

public sealed class EngineIdentity
{
    public int EngineEdition { get; set; }
    public required string Edition { get; set; }
}
