using System.Net;
using System.Diagnostics;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Velyra.Application.DTOs;
using Velyra.Domain.Entities;
using Velyra.Persistence;

namespace Velyra.ApiTests;

public class PagamentosApiTests
    : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;

    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private readonly PagamentoReadBarrierInterceptor _pagamentoReadBarrier = new();
    private WebApplicationFactory<Program> _testFactory = null!;
    private HttpClient _client = null!;

    public PagamentosApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        _testFactory = _factory.WithWebHostBuilder(builder =>
        {
            ApiTestAuth.ConfigureJwt(builder);

            builder.ConfigureServices(services =>
            {
                ApiTestAuth.UseGuidHostResolver(services);

                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType ==
                        typeof(DbContextOptions<AppDbContext>));

                if (descriptor is not null)
                    services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(
                            _dbContainer.GetConnectionString())
                        .AddInterceptors(_pagamentoReadBarrier));
            });
        });

        _client = _testFactory.CreateClient();

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();

        if (_testFactory is not null)
            await _testFactory.DisposeAsync();

        await _dbContainer.DisposeAsync();
    }

    [Fact]
    public async Task CreatePagamento_WithValidData_ShouldReturnCreatedAndPersistPendingPagamento()
    {
        var tenantId = Guid.NewGuid();

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = "Aluno Pagamento",
            Email = "aluno.pagamento@teste.com",
            CPF = "52998224725",
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };

        await using (var context = CreateContext())
        {
            context.Alunos.Add(aluno);
            await context.SaveChangesAsync();
        }

        var vencimento = DateTime.UtcNow.Date.AddDays(10);

        using var createRequest = ApiTestAuth.Request(
            HttpMethod.Post,
            "/api/pagamentos",
            tenantId);

        createRequest.Content = JsonContent.Create(
            new CreatePagamentoDto
            {
                AlunoId = aluno.Id,
                Valor = 150m,
                DataVencimento = vencimento
            });

        using var createResponse =
            await _client.SendAsync(createRequest);

        createResponse.StatusCode.Should()
            .Be(HttpStatusCode.Created);

        var criado = await createResponse.Content
            .ReadFromJsonAsync<PagamentoDto>();

        criado.Should().NotBeNull();
        criado!.Id.Should().NotBe(Guid.Empty);
        criado.AlunoId.Should().Be(aluno.Id);
        criado.AlunoNome.Should().Be(aluno.Nome);
        criado.Valor.Should().Be(150m);
        criado.DataVencimento.Should().Be(vencimento);
        criado.Status.Should().Be(StatusPagamento.Pendente);
        criado.DataPagamento.Should().BeNull();
        criado.MetodoPagamento.Should().BeNull();

        var location = createResponse.Headers.Location;

        location.Should().NotBeNull();

        var consultaPath = location!.IsAbsoluteUri
            ? location.PathAndQuery
            : location.OriginalString;

        consultaPath.Should()
            .Be($"/api/Pagamentos/{criado.Id}");

        using var getRequest = ApiTestAuth.Request(
            HttpMethod.Get,
            consultaPath,
            tenantId);

        using var getResponse =
            await _client.SendAsync(getRequest);

        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var consultado = await getResponse.Content
            .ReadFromJsonAsync<PagamentoDto>();

        consultado.Should().NotBeNull();
        consultado!.Id.Should().Be(criado.Id);
        consultado.AlunoId.Should().Be(aluno.Id);
        consultado.Valor.Should().Be(150m);
        consultado.Status.Should().Be(StatusPagamento.Pendente);
        consultado.DataPagamento.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreatePagamento_WithInvalidValue_ShouldReturn400AndNotPersist(
        decimal valor)
    {
        var tenantId = Guid.NewGuid();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = "Aluno Valor Inválido",
            Email = $"{Guid.NewGuid():N}@teste.com",
            CPF = "52998224725",
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };

        await using (var context = CreateContext())
        {
            context.Alunos.Add(aluno);
            await context.SaveChangesAsync();
        }

        using var request = ApiTestAuth.Request(
            HttpMethod.Post,
            "/api/pagamentos",
            tenantId);

        request.Content = JsonContent.Create(new CreatePagamentoDto
        {
            AlunoId = aluno.Id,
            Valor = valor,
            DataVencimento = DateTime.UtcNow.Date.AddDays(10)
        });

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await using var assertContext = CreateContext();

        var pagamentoFoiCriado = await assertContext.Pagamentos
            .AnyAsync(p => p.AlunoId == aluno.Id);

        pagamentoFoiCriado.Should().BeFalse();
    }

    [Fact]
    public async Task GetPagamentos_WithoutAuthentication_ShouldReturn401Unauthorized()
    {
        using var response = await _client.GetAsync("/api/pagamentos");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetPagamentos_WithAuthentication_ShouldReturnOnlyCurrentTenantPagamentos()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var pagamentoTenantA = await CreatePendingPagamentoAsync(tenantA);
        var pagamentoTenantB = await CreatePendingPagamentoAsync(tenantB);

        using var request = ApiTestAuth.Request(
            HttpMethod.Get,
            "/api/pagamentos",
            tenantA);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pagamentos = await response.Content
            .ReadFromJsonAsync<List<PagamentoDto>>();

        pagamentos.Should().ContainSingle();
        pagamentos![0].Id.Should().Be(pagamentoTenantA.Id);
        pagamentos[0].Id.Should().NotBe(pagamentoTenantB.Id);
    }

    [Fact]
    public async Task GetInadimplentes_ShouldReturnOnlyOverduePendingPagamentosFromCurrentTenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dataHoje = DateTime.UtcNow.Date;

        var vencidoTenantA = await CreatePagamentoAsync(
            tenantA,
            dataHoje.AddDays(-1),
            StatusPagamento.Pendente);

        await CreatePagamentoAsync(tenantA, dataHoje, StatusPagamento.Pendente);
        await CreatePagamentoAsync(
            tenantA,
            dataHoje.AddDays(1),
            StatusPagamento.Pendente);
        await CreatePagamentoAsync(
            tenantA,
            dataHoje.AddDays(-1),
            StatusPagamento.Pago);
        await CreatePagamentoAsync(
            tenantB,
            dataHoje.AddDays(-1),
            StatusPagamento.Pendente);

        using var request = ApiTestAuth.Request(
            HttpMethod.Get,
            "/api/pagamentos/inadimplentes",
            tenantA);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var pagamentos = await response.Content
            .ReadFromJsonAsync<List<PagamentoDto>>();

        pagamentos.Should().ContainSingle();
        pagamentos![0].Id.Should().Be(vencidoTenantA.Id);
        pagamentos[0].Status.Should().Be(StatusPagamento.Atrasado);
    }

    [Fact]
    public async Task GetPagamentoById_FromOtherTenant_ShouldReturn404NotFound()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            Nome = "Aluno Tenant A",
            Email = "aluno.a@teste.com",
            CPF = "52998224725",
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };

        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.Date.AddDays(10),
            DataRegistro = DateTime.UtcNow,
            Status = StatusPagamento.Pendente
        };

        await using (var context = CreateContext())
        {
            context.Alunos.Add(aluno);
            context.Pagamentos.Add(pagamento);
            await context.SaveChangesAsync();
        }

        using var request = ApiTestAuth.Request(
            HttpMethod.Get,
            $"/api/pagamentos/{pagamento.Id}",
            tenantB);

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreatePagamento_ForAlunoFromOtherTenant_ShouldReturn404AndNotPersist()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            Nome = "Aluno Tenant A",
            Email = "aluno.a@teste.com",
            CPF = "52998224725",
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };

        await using (var context = CreateContext())
        {
            context.Alunos.Add(aluno);
            await context.SaveChangesAsync();
        }

        using var request = ApiTestAuth.Request(
            HttpMethod.Post,
            "/api/pagamentos",
            tenantB);

        request.Content = JsonContent.Create(new CreatePagamentoDto
        {
            AlunoId = aluno.Id,
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.Date.AddDays(10)
        });

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        await using var assertContext = CreateContext();

        var pagamentoFoiCriado = await assertContext.Pagamentos
            .AnyAsync(p => p.AlunoId == aluno.Id);

        pagamentoFoiCriado.Should().BeFalse();
    }

    [Fact]
    public async Task BaixarPagamento_WithPendingPagamento_ShouldReturn200AndPersistPago()
    {
        var tenantId = Guid.NewGuid();
        var pagamento = await CreatePendingPagamentoAsync(tenantId);
        var dataPagamento = new DateTime(
            2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);

        using var request = ApiTestAuth.Request(
            HttpMethod.Put,
            $"/api/pagamentos/{pagamento.Id}/baixa",
            tenantId);

        request.Content = JsonContent.Create(new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix",
            DataPagamento = dataPagamento
        });

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var resultado = await response.Content
            .ReadFromJsonAsync<PagamentoDto>();

        resultado.Should().NotBeNull();
        resultado!.Id.Should().Be(pagamento.Id);
        resultado.Status.Should().Be(StatusPagamento.Pago);
        resultado.MetodoPagamento.Should().Be("Pix");
        resultado.DataPagamento.Should().Be(dataPagamento);

        await using var context = CreateContext();

        var salvo = await context.Pagamentos
            .SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pago);
        salvo.MetodoPagamento.Should().Be("Pix");
        salvo.DataPagamento.Should().Be(dataPagamento);
    }

    [Fact]
    public async Task BaixarPagamento_WhenRepeated_ShouldReturn409AndPreserveFirstSettlement()
    {
        var tenantId = Guid.NewGuid();
        var pagamento = await CreatePendingPagamentoAsync(tenantId);
        var dataPagamentoOriginal = new DateTime(
            2026, 10, 25, 12, 0, 0, DateTimeKind.Utc);

        using var firstRequest = ApiTestAuth.Request(
            HttpMethod.Put,
            $"/api/pagamentos/{pagamento.Id}/baixa",
            tenantId);
        firstRequest.Content = JsonContent.Create(new BaixaPagamentoDto
        {
            MetodoPagamento = "Dinheiro",
            DataPagamento = dataPagamentoOriginal
        });

        using var firstResponse = await _client.SendAsync(firstRequest);

        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var repeatedRequest = ApiTestAuth.Request(
            HttpMethod.Put,
            $"/api/pagamentos/{pagamento.Id}/baixa",
            tenantId);
        repeatedRequest.Content = JsonContent.Create(new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix",
            DataPagamento = DateTime.UtcNow
        });

        using var repeatedResponse = await _client.SendAsync(repeatedRequest);

        repeatedResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        await using var assertContext = CreateContext();
        var salvo = await assertContext.Pagamentos
            .SingleAsync(p => p.Id == pagamento.Id);
        salvo.Status.Should().Be(StatusPagamento.Pago);
        salvo.MetodoPagamento.Should().Be("Dinheiro");
        salvo.DataPagamento.Should().Be(dataPagamentoOriginal);
    }

    [Fact]
    public async Task BaixarPagamento_WhenRequestsAreConcurrent_ShouldReturn200And409AndPreserveWinner()
    {
        var tenantId = Guid.NewGuid();
        var pagamento = await CreatePendingPagamentoAsync(tenantId);
        var baixaA = new BaixaPagamentoDto
        {
            MetodoPagamento = "Dinheiro",
            DataPagamento = new DateTime(2026, 10, 25, 12, 0, 0, DateTimeKind.Utc),
            Acompanhamento = "Baixa A"
        };
        var baixaB = new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix",
            DataPagamento = new DateTime(2026, 10, 26, 12, 0, 0, DateTimeKind.Utc),
            Acompanhamento = "Baixa B"
        };

        _pagamentoReadBarrier.SynchronizeNextTwoReads(pagamento.Id);

        var responses = await Task.WhenAll(
            SendBaixaAsync(tenantId, pagamento.Id, baixaA),
            SendBaixaAsync(tenantId, pagamento.Id, baixaB));
        using var responseA = responses[0];
        using var responseB = responses[1];

        responseA.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.Conflict);
        responseB.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.Conflict);
        new[] { responseA.StatusCode, responseB.StatusCode }
            .Should()
            .Contain(HttpStatusCode.OK)
            .And.Contain(HttpStatusCode.Conflict);

        var baixaVencedora = responseA.StatusCode == HttpStatusCode.OK
            ? baixaA
            : baixaB;

        await using var assertContext = CreateContext();
        var salvo = await assertContext.Pagamentos
            .SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pago);
        salvo.MetodoPagamento.Should().Be(baixaVencedora.MetodoPagamento);
        salvo.DataPagamento.Should().Be(baixaVencedora.DataPagamento);
        salvo.Acompanhamento.Should().Be(baixaVencedora.Acompanhamento);
    }

    [Fact]
    public async Task BaixarPagamento_FromOtherTenant_ShouldReturn404AndNotChangePagamento()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var pagamento = await CreatePendingPagamentoAsync(tenantA);

        using var request = ApiTestAuth.Request(
            HttpMethod.Put,
            $"/api/pagamentos/{pagamento.Id}/baixa",
            tenantB);

        request.Content = JsonContent.Create(new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix"
        });

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        await using var context = CreateContext();

        var salvo = await context.Pagamentos
            .SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pendente);
        salvo.DataPagamento.Should().BeNull();
        salvo.MetodoPagamento.Should().BeNull();
        salvo.Valor.Should().Be(pagamento.Valor);
        salvo.AlunoId.Should().Be(pagamento.AlunoId);
    }

    private async Task<Pagamento> CreatePendingPagamentoAsync(Guid tenantId)
    {
        return await CreatePagamentoAsync(
            tenantId,
            DateTime.UtcNow.Date.AddDays(10),
            StatusPagamento.Pendente);
    }

    private async Task<HttpResponseMessage> SendBaixaAsync(
        Guid tenantId,
        Guid pagamentoId,
        BaixaPagamentoDto dto)
    {
        using var request = ApiTestAuth.Request(
            HttpMethod.Put,
            $"/api/pagamentos/{pagamentoId}/baixa",
            tenantId);
        request.Content = JsonContent.Create(dto);

        return await _client.SendAsync(request);
    }

    private async Task<Pagamento> CreatePagamentoAsync(
        Guid tenantId,
        DateTime dataVencimento,
        string status)
    {
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = "Aluno Baixa",
            Email = $"{Guid.NewGuid():N}@teste.com",
            CPF = Guid.NewGuid().ToString("N")[..11],
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };

        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Valor = 150m,
            DataVencimento = dataVencimento,
            DataRegistro = DateTime.UtcNow,
            Status = status,
            DataPagamento = status == StatusPagamento.Pago
                ? DateTime.UtcNow
                : null,
            MetodoPagamento = status == StatusPagamento.Pago ? "Pix" : null
        };

        await using var context = CreateContext();

        context.Alunos.Add(aluno);
        context.Pagamentos.Add(pagamento);
        await context.SaveChangesAsync();

        return pagamento;
    }

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_dbContainer.GetConnectionString())
            .Options;

        return new AppDbContext(options);
    }

    private sealed class PagamentoReadBarrierInterceptor : IMaterializationInterceptor
    {
        private readonly object _sync = new();
        private Guid _pagamentoId;
        private int _remainingReads;

        public void SynchronizeNextTwoReads(Guid pagamentoId)
        {
            lock (_sync)
            {
                _pagamentoId = pagamentoId;
                _remainingReads = 2;
            }
        }

        public object InitializedInstance(
            MaterializationInterceptionData materializationData,
            object entity)
        {
            if (entity is not Pagamento pagamento)
            {
                return entity;
            }

            lock (_sync)
            {
                if (pagamento.Id != _pagamentoId ||
                    _remainingReads == 0)
                {
                    return entity;
                }

                _remainingReads--;
                if (_remainingReads == 0)
                    Monitor.PulseAll(_sync);
                else
                {
                    var stopwatch = Stopwatch.StartNew();
                    var timeout = TimeSpan.FromSeconds(15);
                    while (_remainingReads > 0)
                    {
                        var remainingTime = timeout - stopwatch.Elapsed;
                        if (remainingTime <= TimeSpan.Zero ||
                            !Monitor.Wait(_sync, remainingTime))
                        {
                            _remainingReads = 0;
                            Monitor.PulseAll(_sync);
                            throw new TimeoutException(
                                "A barreira de leitura de pagamentos não foi alcançada em 15 segundos.");
                        }
                    }
                }
            }

            return entity;
        }
    }
}
