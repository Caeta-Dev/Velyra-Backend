using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Velyra.Api.Providers;
using Velyra.Domain.Entities;
using Velyra.Domain.Repositories;

namespace Velyra.ApiTests;

public class SubdomainLoginTenantResolverTests
{
    [Theory]
    [InlineData("academia.localhost", true)]
    [InlineData("ACADEMIA.localhost:5001", true)]
    [InlineData("localhost", false)]
    [InlineData("academia.outro.test", false)]
    [InlineData("outro.academia.localhost", false)]
    [InlineData("-academia.localhost", false)]
    public async Task ResolveTenantId_ShouldUseOnlyOneValidSubdomain(string host, bool expected)
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Nome = "Academia", Slug = "academia" };
        var repository = new StubTenantRepository(tenant);
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext()
        };
        accessor.HttpContext.Request.Host = new HostString(host);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TenantRouting:BaseDomain"] = "localhost"
            })
            .Build();

        var resolver = new SubdomainLoginTenantResolver(accessor, repository, configuration);

        var result = await resolver.ResolveTenantIdAsync();

        result.Should().Be(expected ? tenant.Id : null);
        repository.LookupCount.Should().Be(expected ? 1 : 0);
    }

    [Fact]
    public async Task ResolveTenantId_UnknownSlug_ShouldNotResolveTenant()
    {
        var repository = new StubTenantRepository(null);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        accessor.HttpContext.Request.Host = new HostString("desconhecida.localhost");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TenantRouting:BaseDomain"] = "localhost"
            })
            .Build();

        var resolver = new SubdomainLoginTenantResolver(accessor, repository, configuration);

        (await resolver.ResolveTenantIdAsync()).Should().BeNull();
        repository.LookupCount.Should().Be(1);
    }

    private sealed class StubTenantRepository(Tenant? tenant) : ITenantRepository
    {
        public int LookupCount { get; private set; }

        public Task<Tenant?> GetBySlugAsync(string slug)
        {
            LookupCount++;
            return Task.FromResult(tenant?.Slug == slug ? tenant : null);
        }
    }
}
