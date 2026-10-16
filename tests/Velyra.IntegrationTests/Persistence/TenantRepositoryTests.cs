using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.IntegrationTests.Database;
using Velyra.Persistence.Repositories;

namespace Velyra.IntegrationTests.Persistence;

public class TenantRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public TenantRepositoryTests(DatabaseFixture fixture)
    {
        _contextFactory = new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task GetBySlug_ShouldFindOnlyMatchingTenant()
    {
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(), Nome = "Academia Vida",
            Slug = $"academia-{Guid.NewGuid():N}"
        };

        await using var context = _contextFactory.CreateContext();
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync();

        await using var readContext = _contextFactory.CreateContext();
        var repository = new TenantRepository(readContext);

        (await repository.GetBySlugAsync(tenant.Slug))!.Id.Should().Be(tenant.Id);
        (await repository.GetBySlugAsync("inexistente")).Should().BeNull();
    }

    [Fact]
    public async Task Slug_ShouldBeUnique()
    {
        var slug = $"academia-{Guid.NewGuid():N}";
        await using var context = _contextFactory.CreateContext();
        context.Tenants.Add(new Tenant { Id = Guid.NewGuid(), Nome = "A", Slug = slug });
        await context.SaveChangesAsync();

        await using var duplicateContext = _contextFactory.CreateContext();
        duplicateContext.Tenants.Add(new Tenant { Id = Guid.NewGuid(), Nome = "B", Slug = slug });

        var act = async () => await duplicateContext.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
