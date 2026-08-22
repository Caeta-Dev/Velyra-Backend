using Microsoft.EntityFrameworkCore;
using Velyra.Persistence;

namespace Velyra.IntegrationTests.Database;

public class TestDbContextFactory
{
    private readonly string _connectionString;

    public TestDbContextFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        var context = new AppDbContext(options);
        return context;
    }
}
