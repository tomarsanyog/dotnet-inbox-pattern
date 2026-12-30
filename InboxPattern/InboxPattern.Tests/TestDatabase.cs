using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InboxPattern.Tests;

// File-based SQLite so several contexts (like separate workers) share one database.
// The EF Core InMemory provider is not used because it does not behave like a real database.
public sealed class TestDatabase : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), $"inbox-{Guid.NewGuid():N}.db");

    public TestDatabase()
    {
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_file}")
            .Options);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_file); } catch (IOException) { }
    }
}
