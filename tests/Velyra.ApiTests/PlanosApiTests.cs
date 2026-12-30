using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Velyra.Application.DTOs;
using Velyra.Persistence;
using Xunit;

namespace Velyra.ApiTests;

public class PlanosApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;

    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private HttpClient _client = null!;

    public PlanosApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        _client = _factory.WithWebHostBuilder(builder =>
        {
            ApiTestAuth.ConfigureJwt(builder);
            builder.ConfigureServices(services =>
            {
                ApiTestAuth.UseGuidHostResolver(services);
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseSqlServer(_dbContainer.GetConnectionString());
                });
            });
        }).CreateClient();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;

        using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
    }

    [Fact]
    public async Task GetPlanos_WithoutAuthentication_ShouldReturn401Unauthorized()
    {
        var response = await _client.GetAsync("/api/planos");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetPlanos_WithInvalidToken_ShouldReturn401Unauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/planos");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreatePlano_WithValidData_ShouldReturnCreated()
    {
        var tenantId = Guid.NewGuid();

        var request = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantId);
        request.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Muay Thai",
            Descricao = "Plano mensal",
            Valor = 150m,
            DuracaoMeses = 1
        });

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var plano = await response.Content.ReadFromJsonAsync<PlanoDto>();

        plano.Should().NotBeNull();
        plano!.Nome.Should().Be("Plano Muay Thai");
        plano.Valor.Should().Be(150m);
        plano.Ativo.Should().BeTrue();
        plano.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task CreatePlano_WithZeroValue_ShouldReturn400BadRequest()
    {
        var tenantId = Guid.NewGuid();

        var request = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantId);
        request.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Inválido",
            Descricao = "Teste",
            Valor = 0m,
            DuracaoMeses = 1
        });

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetPlanos_ShouldReturnOnlyPlansFromCurrentTenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var reqA = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantA);
        reqA.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Tenant A",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var reqB = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantB);
        reqB.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Tenant B",
            Valor = 200m,
            DuracaoMeses = 1
        });

        var respA = await _client.SendAsync(reqA);
        var respB = await _client.SendAsync(reqB);

        respA.StatusCode.Should().Be(HttpStatusCode.Created);
        respB.StatusCode.Should().Be(HttpStatusCode.Created);

        var query = ApiTestAuth.Request(HttpMethod.Get, "/api/planos", tenantA);

        var response = await _client.SendAsync(query);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var planos = await response.Content
            .ReadFromJsonAsync<IEnumerable<PlanoDto>>();

        planos.Should().NotBeNull();

        var lista = planos!.ToList();

        lista.Should().ContainSingle();
        lista[0].Nome.Should().Be("Plano Tenant A");
    }

    [Fact]
    public async Task GetPlanoById_FromOtherTenant_ShouldReturn404NotFound()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var createRequest = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantA);
        createRequest.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Privado A",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var createResponse = await _client.SendAsync(createRequest);

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var plano = await createResponse.Content.ReadFromJsonAsync<PlanoDto>();

        var request = ApiTestAuth.Request(HttpMethod.Get, $"/api/planos/{plano!.Id}", tenantB);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdatePlano_WithValidData_ShouldReturnNoContent()
    {
        var tenantId = Guid.NewGuid();

        var createRequest = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantId);
        createRequest.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Original",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var createResponse = await _client.SendAsync(createRequest);

        var plano = await createResponse.Content.ReadFromJsonAsync<PlanoDto>();

        var updateRequest = ApiTestAuth.Request(HttpMethod.Put, $"/api/planos/{plano!.Id}", tenantId);
        updateRequest.Content = JsonContent.Create(new UpdatePlanoDto
        {
            Nome = "Plano Atualizado",
            Descricao = "Alterado",
            Valor = 180m,
            DuracaoMeses = 2,
            Ativo = false
        });

        var response = await _client.SendAsync(updateRequest);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UpdatePlano_FromOtherTenant_ShouldReturn404NotFound()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var createRequest = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantA);
        createRequest.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Tenant A",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var createResponse = await _client.SendAsync(createRequest);

        var plano = await createResponse.Content.ReadFromJsonAsync<PlanoDto>();

        var updateRequest = ApiTestAuth.Request(HttpMethod.Put, $"/api/planos/{plano!.Id}", tenantB);
        updateRequest.Content = JsonContent.Create(new UpdatePlanoDto
        {
            Nome = "Tentativa indevida",
            Valor = 200m,
            DuracaoMeses = 1,
            Ativo = true
        });

        var response = await _client.SendAsync(updateRequest);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;
        await using var context = new AppDbContext(options);
        var persisted = await context.Planos.SingleAsync(p => p.Id == plano.Id);
        persisted.TenantId.Should().Be(tenantA);
        persisted.Nome.Should().Be(plano.Nome);
        persisted.Descricao.Should().Be(plano.Descricao);
        persisted.Valor.Should().Be(plano.Valor);
        persisted.DuracaoMeses.Should().Be(plano.DuracaoMeses);
        persisted.Ativo.Should().Be(plano.Ativo);
    }

    [Fact]
    public async Task DeletePlano_FromOtherTenant_ShouldReturn404AndKeepPlano()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var createRequest = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantA);
        createRequest.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano Tenant A",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var createResponse = await _client.SendAsync(createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var plano = await createResponse.Content.ReadFromJsonAsync<PlanoDto>();

        var deleteRequest = ApiTestAuth.Request(
            HttpMethod.Delete,
            $"/api/planos/{plano!.Id}",
            tenantB);

        var response = await _client.SendAsync(deleteRequest);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;
        await using var context = new AppDbContext(options);
        var persisted = await context.Planos.SingleAsync(p => p.Id == plano.Id);
        persisted.TenantId.Should().Be(tenantA);
        persisted.Nome.Should().Be("Plano Tenant A");
    }

    [Fact]
    public async Task DeletePlano_FromSameTenant_ShouldReturnNoContentAndRemovePlano()
    {
        var tenantId = Guid.NewGuid();
        var createRequest = ApiTestAuth.Request(HttpMethod.Post, "/api/planos", tenantId);
        createRequest.Content = JsonContent.Create(new CreatePlanoDto
        {
            Nome = "Plano para exclusão",
            Valor = 100m,
            DuracaoMeses = 1
        });

        var createResponse = await _client.SendAsync(createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var plano = await createResponse.Content.ReadFromJsonAsync<PlanoDto>();

        var deleteRequest = ApiTestAuth.Request(
            HttpMethod.Delete,
            $"/api/planos/{plano!.Id}",
            tenantId);

        var response = await _client.SendAsync(deleteRequest);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;
        await using var context = new AppDbContext(options);
        (await context.Planos.AnyAsync(p => p.Id == plano.Id)).Should().BeFalse();
    }
}
