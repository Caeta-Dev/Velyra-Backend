using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using FluentAssertions;
using Xunit;
using Velyra.Application.DTOs;
using Velyra.Api.Controllers;
using Velyra.Persistence;
using Velyra.Domain.Entities;

namespace Velyra.ApiTests;

public class AlunosApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private HttpClient _client = null!;

    public AlunosApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        _client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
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

        // Aplicar migrations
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
    public async Task Request_WithoutTenantHeader_ShouldReturn403Forbidden()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/alunos");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Request_WithInvalidTenantHeader_ShouldReturn400BadRequest()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/alunos");
        request.Headers.Add("X-Tenant-Id", "not-a-guid");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetAlunos_ShouldReturnOnlyTenantSpecificAlunos()
    {
        // Arrange
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // Salvar aluno no tenant A
        var reqA = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        reqA.Headers.Add("X-Tenant-Id", tenantA.ToString());
        reqA.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant A",
            Email = "alunoA@email.com",
            CPF = "05391510929", // Válido
            DataNascimento = new DateOnly(1995, 5, 15)
        });

        // Salvar aluno no tenant B
        var reqB = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        reqB.Headers.Add("X-Tenant-Id", tenantB.ToString());
        reqB.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant B",
            Email = "alunoB@email.com",
            CPF = "30030030030", // Válido diferente
            DataNascimento = new DateOnly(1990, 8, 20)
        });

        var respA = await _client.SendAsync(reqA);
        respA.StatusCode.Should().Be(HttpStatusCode.Created);

        var respB = await _client.SendAsync(reqB);
        respB.StatusCode.Should().Be(HttpStatusCode.Created);

        // Act - Consultar apenas tenant A
        var queryReq = new HttpRequestMessage(HttpMethod.Get, "/alunos?pageNumber=1&pageSize=10");
        queryReq.Headers.Add("X-Tenant-Id", tenantA.ToString());
        
        var queryResp = await _client.SendAsync(queryReq);

        // Assert
        queryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await queryResp.Content.ReadFromJsonAsync<PagedResultDto<AlunoDto>>();
        
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(1);
        result.Items.First().Nome.Should().Be("Aluno Tenant A");
    }

    [Fact]
    public async Task CreateAluno_WithDuplicateCpfInSameTenant_ShouldReturn409Conflict()
    {
        // Arrange
        var tenant = Guid.NewGuid();
        var cpfShared = "05391510929";

        var req1 = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        req1.Headers.Add("X-Tenant-Id", tenant.ToString());
        req1.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Primeiro Aluno",
            Email = "prim@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var req2 = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        req2.Headers.Add("X-Tenant-Id", tenant.ToString());
        req2.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Segundo Aluno",
            Email = "seg@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        // Act
        var resp1 = await _client.SendAsync(req1);
        resp1.StatusCode.Should().Be(HttpStatusCode.Created);

        var resp2 = await _client.SendAsync(req2);

        // Assert
        resp2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateAluno_WithSameCpfInDifferentTenants_ShouldBeAllowed()
    {
        // Arrange
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var cpfShared = "05391510929";

        var reqA = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        reqA.Headers.Add("X-Tenant-Id", tenantA.ToString());
        reqA.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant A",
            Email = "a@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var reqB = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        reqB.Headers.Add("X-Tenant-Id", tenantB.ToString());
        reqB.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant B",
            Email = "b@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        // Act
        var respA = await _client.SendAsync(reqA);
        var respB = await _client.SendAsync(reqB);

        // Assert
        respA.StatusCode.Should().Be(HttpStatusCode.Created);
        respB.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task UpdateStatus_WithValidStatus_ShouldReturnNoContent()
    {
        // Arrange
        var tenant = Guid.NewGuid();
        var req = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        req.Headers.Add("X-Tenant-Id", tenant.ToString());
        req.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Status",
            Email = "status@email.com",
            CPF = "05391510929",
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var resp = await _client.SendAsync(req);
        var created = await resp.Content.ReadFromJsonAsync<AlunoDto>();

        // Act
        var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/alunos/{created!.Id}/status");
        updateReq.Headers.Add("X-Tenant-Id", tenant.ToString());
        updateReq.Content = JsonContent.Create(new UpdateAlunoStatusDto { Status = "Inativo" });

        var updateResp = await _client.SendAsync(updateReq);

        // Assert
        updateResp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UpdateStatus_OfOtherTenant_ShouldReturn404NotFound()
    {
        // Arrange
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var req = new HttpRequestMessage(HttpMethod.Post, "/alunos");
        req.Headers.Add("X-Tenant-Id", tenantA.ToString());
        req.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant A",
            Email = "alunoA@email.com",
            CPF = "05391510929",
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var resp = await _client.SendAsync(req);
        var created = await resp.Content.ReadFromJsonAsync<AlunoDto>();

        // Act - Tentar alterar com o tenant B
        var updateReq = new HttpRequestMessage(HttpMethod.Put, $"/alunos/{created!.Id}/status");
        updateReq.Headers.Add("X-Tenant-Id", tenantB.ToString());
        updateReq.Content = JsonContent.Create(new UpdateAlunoStatusDto { Status = "Inativo" });

        var updateResp = await _client.SendAsync(updateReq);

        // Assert - Deve retornar 404 para não vazar a existência do recurso
        updateResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
