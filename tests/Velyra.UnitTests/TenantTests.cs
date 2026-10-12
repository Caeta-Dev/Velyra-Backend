using FluentAssertions;
using Velyra.Domain.Entities;

namespace Velyra.UnitTests;

public class TenantTests
{
    [Fact]
    public void Slug_ShouldNormalizeUppercaseForHostLookup()
    {
        var tenant = new Tenant { Slug = "Academia-Vida" };

        tenant.Slug.Should().Be("academia-vida");
    }
}
