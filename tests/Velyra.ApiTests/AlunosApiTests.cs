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
    public async Task Request_WithoutAuthentication_ShouldReturn401Unauthorized()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/alunos");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Request_WithInvalidToken_ShouldReturn401Unauthorized()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/alunos");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "invalid-token");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAlunos_ShouldReturnOnlyTenantSpecificAlunos()
    {
        // Arrange
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        // Salvar aluno no tenant A
        var reqA = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenantA);
        reqA.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant A",
            Email = "alunoA@email.com",
            CPF = "05391510929", // Válido
            DataNascimento = new DateOnly(1995, 5, 15)
        });

        // Salvar aluno no tenant B
        var reqB = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenantB);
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
        var queryReq = ApiTestAuth.Request(HttpMethod.Get, "/alunos?pageNumber=1&pageSize=10", tenantA);
        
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

        var req1 = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenant);
        req1.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Primeiro Aluno",
            Email = "prim@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var req2 = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenant);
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

        var reqA = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenantA);
        reqA.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Aluno Tenant A",
            Email = "a@email.com",
            CPF = cpfShared,
            DataNascimento = new DateOnly(2000, 1, 1)
        });

        var reqB = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenantB);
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
        var req = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenant);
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
        var updateReq = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{created!.Id}/status", tenant);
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

        var req = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenantA);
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
        var updateReq = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{created!.Id}/status", tenantB);
        updateReq.Content = JsonContent.Create(new UpdateAlunoStatusDto { Status = "Inativo" });

        var updateResp = await _client.SendAsync(updateReq);

        // Assert - Deve retornar 404 para não vazar a existência do recurso
        updateResp.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;
        await using var context = new AppDbContext(options);
        var persisted = await context.Alunos.SingleAsync(a => a.Id == created.Id);
        persisted.TenantId.Should().Be(tenantA);
        persisted.Ativo.Should().Be(created.Ativo);
    }

    [Fact]
    public async Task GetAndUpdateAluno_OwnTenant_ShouldReturnAndPersistChanges()
    {
        var tenant = Guid.NewGuid();
        var create = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenant);
        create.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Cadastro inicial", Email = "initial@example.com", CPF = "05391510929",
            DataNascimento = new DateOnly(2000, 1, 1)
        });
        var createdResponse = await _client.SendAsync(create);
        createdResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createdResponse.Content.ReadFromJsonAsync<AlunoDto>())!;

        var get = await _client.SendAsync(ApiTestAuth.Request(HttpMethod.Get, $"/alunos/{created.Id}", tenant));
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        (await get.Content.ReadFromJsonAsync<AlunoDto>())!.Nome.Should().Be("Cadastro inicial");

        var update = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{created.Id}", tenant);
        update.Content = JsonContent.Create(new UpdateAlunoDto
        {
            Nome = "Cadastro atualizado", Email = "updated@example.com", CPF = "05391510929",
            DataNascimento = new DateOnly(2001, 2, 3)
        });
        var updated = await _client.SendAsync(update);
        updated.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var persistedResponse = await _client.SendAsync(ApiTestAuth.Request(HttpMethod.Get, $"/alunos/{created.Id}", tenant));
        var persisted = (await persistedResponse.Content.ReadFromJsonAsync<AlunoDto>())!;
        persisted.Nome.Should().Be("Cadastro atualizado");
        persisted.Email.Should().Be("updated@example.com");
        persisted.DataNascimento.Should().Be(new DateOnly(2001, 2, 3));
    }

    [Fact]
    public async Task GetAndUpdateAluno_OtherTenant_ShouldReturn404AndLeaveDataUnchanged()
    {
        var ownerTenant = Guid.NewGuid();
        var otherTenant = Guid.NewGuid();
        var create = ApiTestAuth.Request(HttpMethod.Post, "/alunos", ownerTenant);
        create.Content = JsonContent.Create(new CreateAlunoDto
        {
            Nome = "Privado", Email = "private@example.com", CPF = "05391510929",
            DataNascimento = new DateOnly(2000, 1, 1)
        });
        var createdResponse = await _client.SendAsync(create);
        var created = (await createdResponse.Content.ReadFromJsonAsync<AlunoDto>())!;

        var get = await _client.SendAsync(ApiTestAuth.Request(HttpMethod.Get, $"/alunos/{created.Id}", otherTenant));
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var update = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{created.Id}", otherTenant);
        update.Content = JsonContent.Create(new UpdateAlunoDto
        {
            Nome = "Tentativa", Email = "attempt@example.com", CPF = "05391510929",
            DataNascimento = new DateOnly(2002, 4, 5)
        });
        var updateResponse = await _client.SendAsync(update);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_dbContainer.GetConnectionString()).Options;
        await using var context = new AppDbContext(options);
        var persisted = await context.Alunos.SingleAsync(a => a.Id == created.Id);
        persisted.TenantId.Should().Be(ownerTenant);
        persisted.Nome.Should().Be("Privado");
        persisted.Email.Should().Be("private@example.com");
        persisted.DataNascimento.Should().Be(new DateOnly(2000, 1, 1));
    }

    [Fact]
    public async Task GetAndUpdateAluno_MissingId_ShouldReturn404()
    {
        var tenant = Guid.NewGuid();
        var missingId = Guid.NewGuid();
        var get = await _client.SendAsync(ApiTestAuth.Request(HttpMethod.Get, $"/alunos/{missingId}", tenant));
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var update = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{missingId}", tenant);
        update.Content = JsonContent.Create(new UpdateAlunoDto
        {
            Nome = "Aluno", Email = "aluno@example.com", CPF = "05391510929",
            DataNascimento = new DateOnly(2000, 1, 1)
        });
        var response = await _client.SendAsync(update);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateAluno_InvalidOrDuplicateCpf_ShouldReturn400Or409()
    {
        var tenant = Guid.NewGuid();
        async Task<AlunoDto> Create(string name, string cpf)
        {
            var request = ApiTestAuth.Request(HttpMethod.Post, "/alunos", tenant);
            request.Content = JsonContent.Create(new CreateAlunoDto
            {
                Nome = name, Email = $"{Guid.NewGuid():N}@example.com", CPF = cpf,
                DataNascimento = new DateOnly(2000, 1, 1)
            });
            var response = await _client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            return (await response.Content.ReadFromJsonAsync<AlunoDto>())!;
        }

        var first = await Create("Aluno primeiro", "05391510929");
        await Create("Aluno segundo", "30030030030");
        var invalid = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{first.Id}", tenant);
        invalid.Content = JsonContent.Create(new UpdateAlunoDto
        {
            Nome = "Inválido", Email = "invalid@example.com", CPF = "12345678901",
            DataNascimento = new DateOnly(2000, 1, 1)
        });
        (await _client.SendAsync(invalid)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var duplicate = ApiTestAuth.Request(HttpMethod.Put, $"/alunos/{first.Id}", tenant);
        duplicate.Content = JsonContent.Create(new UpdateAlunoDto
        {
            Nome = "Duplicado", Email = "duplicate@example.com", CPF = "30030030030",
            DataNascimento = new DateOnly(2000, 1, 1)
        });
        (await _client.SendAsync(duplicate)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
