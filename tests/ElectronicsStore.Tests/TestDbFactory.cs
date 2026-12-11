using ElectronicsStore.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Tests;

/// <summary>
/// Фабрика контекстов поверх SQLite в памяти. Одно открытое соединение
/// сохраняет схему и данные на время выполнения отдельного теста.
/// </summary>
public sealed class TestDbFactory : IDbContextFactory<AppDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDbFactory(bool seed = false)
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        using var db = CreateDbContext();
        db.Database.EnsureCreated();

        if (seed)
        {
            DbInitializer
                .InitializeAsync(db, new Core.Security.PasswordHasher())
                .GetAwaiter()
                .GetResult();
        }
    }

    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new AppDbContext(options);
    }

    public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(CreateDbContext());

    public void Dispose() => _connection.Dispose();
}
