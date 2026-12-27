using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.IntegrationTests.Database;
using Velyra.Persistence.Repositories;
using Xunit;

namespace Velyra.IntegrationTests.Persistence;

public class PagamentoRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly TestDbContextFactory _contextFactory;

    public PagamentoRepositoryTests(DatabaseFixture fixture)
    {
        _contextFactory =
            new TestDbContextFactory(fixture.ConnectionString);
    }

    [Fact]
    public async Task GetById_ShouldReturnPagamentoFromCurrentTenant()
    {
        var tenant = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var aluno = CreateAluno(tenant.TenantId);
        var pagamento = CreatePagamento(aluno);

        await using (var context = _contextFactory.CreateContext())
        {
            context.Alunos.Add(aluno);
            context.Pagamentos.Add(pagamento);
            await context.SaveChangesAsync();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var repository = new PagamentoRepository(
            assertContext,
            tenant);

        var result = await repository.GetByIdAsync(pagamento.Id);

        result.Should().NotBeNull();
        result!.Id.Should().Be(pagamento.Id);
        result.AlunoId.Should().Be(aluno.Id);
        result.Aluno.Should().NotBeNull();
        result.Aluno!.TenantId.Should().Be(tenant.TenantId);
    }

    [Fact]
    public async Task GetById_ShouldNotReturnPagamentoFromAnotherTenant()
    {
        var tenantA = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var tenantB = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var alunoTenantA = CreateAluno(tenantA.TenantId);
        var pagamentoTenantA = CreatePagamento(alunoTenantA);

        await using (var context = _contextFactory.CreateContext())
        {
            context.Alunos.Add(alunoTenantA);
            context.Pagamentos.Add(pagamentoTenantA);
            await context.SaveChangesAsync();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var repositoryTenantB = new PagamentoRepository(
            assertContext,
            tenantB);

        var result = await repositoryTenantB
            .GetByIdAsync(pagamentoTenantA.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAll_ShouldReturnOnlyPagamentosFromCurrentTenant()
    {
        var tenantA = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var tenantB = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var alunoTenantA = CreateAluno(tenantA.TenantId);
        var alunoTenantB = CreateAluno(tenantB.TenantId);

        var pagamentoTenantA = CreatePagamento(alunoTenantA);
        var pagamentoTenantB = CreatePagamento(alunoTenantB);

        await using (var context = _contextFactory.CreateContext())
        {
            context.Alunos.AddRange(
                alunoTenantA,
                alunoTenantB);

            context.Pagamentos.AddRange(
                pagamentoTenantA,
                pagamentoTenantB);

            await context.SaveChangesAsync();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var repositoryTenantA = new PagamentoRepository(
            assertContext,
            tenantA);

        var result = (await repositoryTenantA
            .GetAllAsync())
            .ToList();

        result.Should()
            .Contain(p => p.Id == pagamentoTenantA.Id);

        result.Should()
            .NotContain(p => p.Id == pagamentoTenantB.Id);

        result.Should()
            .OnlyContain(p =>
                p.Aluno!.TenantId == tenantA.TenantId);
    }

    [Fact]
    public async Task GetInadimplentes_ShouldReturnOnlyOverduePendingPagamentosFromCurrentTenant()
    {
        var dataReferencia = new DateTime(2026, 10, 25);

        var tenantA = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var tenantB = new TestTenantProvider
        {
            TenantId = Guid.NewGuid()
        };

        var alunoTenantA = CreateAluno(tenantA.TenantId);
        var alunoTenantB = CreateAluno(tenantB.TenantId);

        var vencidoTenantA = CreatePagamento(
            alunoTenantA,
            StatusPagamento.Pendente,
            dataReferencia.AddDays(-5));

        var futuroTenantA = CreatePagamento(
            alunoTenantA,
            StatusPagamento.Pendente,
            dataReferencia.AddDays(5));

        var venceNaReferencia = CreatePagamento(
            alunoTenantA,
            StatusPagamento.Pendente,
            dataReferencia);

        var pagoTenantA = CreatePagamento(
            alunoTenantA,
            StatusPagamento.Pago,
            dataReferencia.AddDays(-5));

        var vencidoTenantB = CreatePagamento(
            alunoTenantB,
            StatusPagamento.Pendente,
            dataReferencia.AddDays(-5));

        await using (var context = _contextFactory.CreateContext())
        {
            context.Alunos.AddRange(
                alunoTenantA,
                alunoTenantB);

            context.Pagamentos.AddRange(
                vencidoTenantA,
                futuroTenantA,
                venceNaReferencia,
                pagoTenantA,
                vencidoTenantB);

            await context.SaveChangesAsync();
        }

        await using var assertContext = _contextFactory.CreateContext();

        var repositoryTenantA = new PagamentoRepository(
            assertContext,
            tenantA);

        var result = (await repositoryTenantA
            .GetInadimplentesAsync(dataReferencia))
            .ToList();

        result.Should().ContainSingle();
        result[0].Id.Should().Be(vencidoTenantA.Id);

        result.Should()
            .NotContain(p => p.Id == futuroTenantA.Id);

        result.Should()
            .NotContain(p => p.Id == venceNaReferencia.Id);

        result.Should()
            .NotContain(p => p.Id == pagoTenantA.Id);

        result.Should()
            .NotContain(p => p.Id == vencidoTenantB.Id);

        result.Should()
            .OnlyContain(p =>
                p.Status == StatusPagamento.Pendente &&
                p.DataVencimento < dataReferencia &&
                p.Aluno!.TenantId == tenantA.TenantId);
    }

    [Fact]
    public async Task TryBaixar_ShouldPersistSettlementForPendingPagamentoInCurrentTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.NewGuid() };
        var aluno = CreateAluno(tenant.TenantId);
        var pagamento = CreatePagamento(aluno);

        await using (var seedContext = _contextFactory.CreateContext())
        {
            seedContext.Alunos.Add(aluno);
            seedContext.Pagamentos.Add(pagamento);
            await seedContext.SaveChangesAsync();
        }

        var dataPagamento = DateTime.UtcNow;
        var pagamentoAtualizado = new Pagamento
        {
            Id = pagamento.Id,
            Status = StatusPagamento.Pago,
            MetodoPagamento = "Pix",
            DataPagamento = dataPagamento,
            Acompanhamento = "Baixa validada"
        };

        await using (var updateContext = _contextFactory.CreateContext())
        {
            var repository = new PagamentoRepository(updateContext, tenant);

            (await repository.TryBaixarAsync(pagamentoAtualizado)).Should().BeTrue();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var salvo = await assertContext.Pagamentos.SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pago);
        salvo.MetodoPagamento.Should().Be("Pix");
        salvo.DataPagamento.Should().Be(dataPagamento);
        salvo.Acompanhamento.Should().Be("Baixa validada");
    }

    [Fact]
    public async Task TryBaixar_FromAnotherTenant_ShouldReturnFalseAndPreservePagamento()
    {
        var tenantA = new TestTenantProvider { TenantId = Guid.NewGuid() };
        var tenantB = new TestTenantProvider { TenantId = Guid.NewGuid() };
        var aluno = CreateAluno(tenantA.TenantId);
        var pagamento = CreatePagamento(aluno);

        await using (var seedContext = _contextFactory.CreateContext())
        {
            seedContext.Alunos.Add(aluno);
            seedContext.Pagamentos.Add(pagamento);
            await seedContext.SaveChangesAsync();
        }

        pagamento.Status = StatusPagamento.Pago;
        pagamento.MetodoPagamento = "Dinheiro";
        pagamento.DataPagamento = DateTime.UtcNow;
        pagamento.Acompanhamento = "Tentativa cruzada";

        await using (var updateContext = _contextFactory.CreateContext())
        {
            var repository = new PagamentoRepository(updateContext, tenantB);

            (await repository.TryBaixarAsync(pagamento)).Should().BeFalse();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var salvo = await assertContext.Pagamentos.SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pendente);
        salvo.MetodoPagamento.Should().BeNull();
        salvo.DataPagamento.Should().BeNull();
        salvo.Acompanhamento.Should().BeNull();
    }

    [Fact]
    public async Task TryBaixar_WhenPagamentoIsAlreadyPaid_ShouldReturnFalseAndPreserveFirstSettlement()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.NewGuid() };
        var aluno = CreateAluno(tenant.TenantId);
        var primeiraBaixa = DateTime.UtcNow.AddMinutes(-10);
        var pagamento = CreatePagamento(aluno, StatusPagamento.Pago);
        pagamento.MetodoPagamento = "Cartão";
        pagamento.DataPagamento = primeiraBaixa;

        await using (var seedContext = _contextFactory.CreateContext())
        {
            seedContext.Alunos.Add(aluno);
            seedContext.Pagamentos.Add(pagamento);
            await seedContext.SaveChangesAsync();
        }

        pagamento.MetodoPagamento = "Pix";
        pagamento.DataPagamento = DateTime.UtcNow;
        pagamento.Acompanhamento = "Tentativa repetida";

        await using (var updateContext = _contextFactory.CreateContext())
        {
            var repository = new PagamentoRepository(updateContext, tenant);

            (await repository.TryBaixarAsync(pagamento)).Should().BeFalse();
        }

        await using var assertContext = _contextFactory.CreateContext();
        var salvo = await assertContext.Pagamentos.SingleAsync(p => p.Id == pagamento.Id);

        salvo.Status.Should().Be(StatusPagamento.Pago);
        salvo.MetodoPagamento.Should().Be("Cartão");
        salvo.DataPagamento.Should().Be(primeiraBaixa);
        salvo.Acompanhamento.Should().BeNull();
    }

    private static Aluno CreateAluno(Guid tenantId)
    {
        return new Aluno
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Nome = $"Aluno {Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@teste.com",
            CPF = Random.Shared
                .NextInt64(10000000000, 99999999999)
                .ToString(),
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };
    }

    private static Pagamento CreatePagamento(
        Aluno aluno,
        string status = StatusPagamento.Pendente,
        DateTime? dataVencimento = null)
    {
        return new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Aluno = aluno,
            Valor = 150m,
            DataVencimento = dataVencimento
                ?? DateTime.UtcNow.AddDays(10),
            DataRegistro = DateTime.UtcNow,
            Status = status,
            DataPagamento = status == StatusPagamento.Pago
                ? DateTime.UtcNow
                : null,
            MetodoPagamento = status == StatusPagamento.Pago
                ? "Pix"
                : null
        };
    }
}
