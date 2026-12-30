using FluentAssertions;
using NSubstitute;
using Velyra.Application.DTOs;
using Velyra.Application.Services;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Repositories;
using Xunit;

namespace Velyra.UnitTests;

public class PagamentoServiceTests
{
    private readonly IPagamentoRepository _pagamentoRepositoryMock;
    private readonly IAlunoRepository _alunoRepositoryMock;
    private readonly PagamentoService _pagamentoService;

    public PagamentoServiceTests()
    {
        _pagamentoRepositoryMock = Substitute.For<IPagamentoRepository>();
        _alunoRepositoryMock = Substitute.For<IAlunoRepository>();

        _pagamentoService = new PagamentoService(
            _pagamentoRepositoryMock,
            _alunoRepositoryMock);
    }

    [Fact]
    public async Task Create_WithValidData_ShouldCreatePendingPagamento()
    {
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Aluno Teste"
        };

        var dto = new CreatePagamentoDto
        {
            AlunoId = aluno.Id,
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(10)
        };

        _alunoRepositoryMock
            .GetByIdAsync(aluno.Id)
            .Returns(aluno);

        Pagamento? pagamentoCriado = null;

        _pagamentoRepositoryMock
            .AddAsync(Arg.Do<Pagamento>(p => pagamentoCriado = p))
            .Returns(Task.CompletedTask);

        var result = await _pagamentoService.CreateAsync(dto);

        result.Status.Should().Be(StatusPagamento.Pendente);
        result.AlunoId.Should().Be(aluno.Id);
        result.Valor.Should().Be(150m);

        pagamentoCriado.Should().NotBeNull();
        pagamentoCriado!.Status.Should().Be(StatusPagamento.Pendente);
        pagamentoCriado.DataPagamento.Should().BeNull();

        await _pagamentoRepositoryMock
            .Received(1)
            .AddAsync(Arg.Any<Pagamento>());

        await _pagamentoRepositoryMock
            .Received(1)
            .SaveChangesAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_WithInvalidValue_ShouldThrowArgumentException(
        decimal valor)
    {
        var dto = new CreatePagamentoDto
        {
            AlunoId = Guid.NewGuid(),
            Valor = valor,
            DataVencimento = DateTime.UtcNow.AddDays(10)
        };

        Func<Task> act = async () =>
            await _pagamentoService.CreateAsync(dto);

        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*valor do pagamento deve ser maior que zero*");

        await _pagamentoRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Pagamento>());
    }

    [Fact]
    public async Task Create_WithEmptyAlunoId_ShouldThrowArgumentException()
    {
        var dto = new CreatePagamentoDto
        {
            AlunoId = Guid.Empty,
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(10)
        };

        Func<Task> act = async () => await _pagamentoService.CreateAsync(dto);

        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*aluno é obrigatório*");

        await _alunoRepositoryMock
            .DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>());
        await _pagamentoRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Pagamento>());
    }

    [Fact]
    public async Task Create_WithDefaultDueDate_ShouldThrowArgumentException()
    {
        var dto = new CreatePagamentoDto
        {
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = default
        };

        Func<Task> act = async () => await _pagamentoService.CreateAsync(dto);

        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*data de vencimento é obrigatória*");

        await _alunoRepositoryMock
            .DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>());
        await _pagamentoRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Pagamento>());
    }

    [Fact]
    public async Task Create_WithAlunoNotFound_ShouldThrowKeyNotFoundException()
    {
        var alunoId = Guid.NewGuid();

        var dto = new CreatePagamentoDto
        {
            AlunoId = alunoId,
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(10)
        };

        _alunoRepositoryMock
            .GetByIdAsync(alunoId)
            .Returns((Aluno)null!);

        Func<Task> act = async () =>
            await _pagamentoService.CreateAsync(dto);

        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("*não foi encontrado neste Tenant*");

        await _pagamentoRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Pagamento>());
    }

    [Fact]
    public async Task GetById_WithOverduePendingPagamento_ShouldReturnAtrasado()
    {
        var pagamentoId = Guid.NewGuid();

        var pagamento = new Pagamento
        {
            Id = pagamentoId,
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(-1),
            DataRegistro = DateTime.UtcNow.AddDays(-10),
            Status = StatusPagamento.Pendente
        };

        _pagamentoRepositoryMock
            .GetByIdAsync(pagamentoId)
            .Returns(pagamento);

        var result = await _pagamentoService.GetByIdAsync(pagamentoId);

        result.Status.Should().Be(StatusPagamento.Atrasado);

        pagamento.Status.Should().Be(StatusPagamento.Pendente);
    }

    [Fact]
    public async Task Baixar_WithPendingPagamento_ShouldMarkAsPago()
    {
        var pagamentoId = Guid.NewGuid();

        var pagamento = new Pagamento
        {
            Id = pagamentoId,
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(-1),
            DataRegistro = DateTime.UtcNow.AddDays(-10),
            Status = StatusPagamento.Pendente
        };

        var dto = new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix"
        };

        _pagamentoRepositoryMock
            .GetByIdAsync(pagamentoId)
            .Returns(pagamento);
        _pagamentoRepositoryMock
            .TryBaixarAsync(pagamento)
            .Returns(true);

        var result = await _pagamentoService.BaixarAsync(
            pagamentoId,
            dto);

        result.Status.Should().Be(StatusPagamento.Pago);
        result.MetodoPagamento.Should().Be("Pix");
        result.DataPagamento.Should().NotBeNull();

        pagamento.Status.Should().Be(StatusPagamento.Pago);

        await _pagamentoRepositoryMock
            .Received(1)
            .TryBaixarAsync(pagamento);

        await _pagamentoRepositoryMock
            .DidNotReceive()
            .SaveChangesAsync();
    }

    [Fact]
    public async Task Baixar_WithAlreadyPaidPagamento_ShouldThrowPagamentoJaPagoException()
    {
        var pagamentoId = Guid.NewGuid();

        var pagamento = new Pagamento
        {
            Id = pagamentoId,
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(-1),
            DataRegistro = DateTime.UtcNow.AddDays(-10),
            DataPagamento = DateTime.UtcNow,
            Status = StatusPagamento.Pago
        };

        var dto = new BaixaPagamentoDto
        {
            MetodoPagamento = "Pix"
        };

        _pagamentoRepositoryMock
            .GetByIdAsync(pagamentoId)
            .Returns(pagamento);

        Func<Task> act = async () =>
            await _pagamentoService.BaixarAsync(pagamentoId, dto);

        await act.Should()
            .ThrowAsync<PagamentoJaPagoException>();

        _pagamentoRepositoryMock
            .DidNotReceive()
            .Update(Arg.Any<Pagamento>());

        await _pagamentoRepositoryMock
            .DidNotReceive()
            .SaveChangesAsync();
    }

    [Fact]
    public async Task Baixar_WithEmptyMetodoPagamento_ShouldThrowArgumentException()
    {
        var dto = new BaixaPagamentoDto { MetodoPagamento = " " };

        Func<Task> act = async () =>
            await _pagamentoService.BaixarAsync(Guid.NewGuid(), dto);

        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*método de pagamento é obrigatório*");

        await _pagamentoRepositoryMock
            .DidNotReceive()
            .GetByIdAsync(Arg.Any<Guid>());
        await _pagamentoRepositoryMock
            .DidNotReceive()
            .TryBaixarAsync(Arg.Any<Pagamento>());
    }

    [Fact]
    public async Task Baixar_WhenConditionalUpdateFails_ShouldThrowPagamentoJaPagoException()
    {
        var pagamentoId = Guid.NewGuid();
        var pagamento = new Pagamento
        {
            Id = pagamentoId,
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(1),
            DataRegistro = DateTime.UtcNow,
            Status = StatusPagamento.Pendente
        };

        _pagamentoRepositoryMock
            .GetByIdAsync(pagamentoId)
            .Returns(pagamento);
        _pagamentoRepositoryMock
            .TryBaixarAsync(pagamento)
            .Returns(false);

        Func<Task> act = async () => await _pagamentoService.BaixarAsync(
            pagamentoId,
            new BaixaPagamentoDto { MetodoPagamento = "Pix" });

        await act.Should()
            .ThrowAsync<PagamentoJaPagoException>();

        await _pagamentoRepositoryMock
            .Received(1)
            .TryBaixarAsync(pagamento);
        await _pagamentoRepositoryMock
            .DidNotReceive()
            .SaveChangesAsync();
    }

    [Fact]
    public async Task GetInadimplentes_ShouldReturnOverduePagamentosAsAtrasado()
    {
        var pagamento = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = Guid.NewGuid(),
            Valor = 150m,
            DataVencimento = DateTime.UtcNow.AddDays(-5),
            DataRegistro = DateTime.UtcNow.AddDays(-10),
            Status = StatusPagamento.Pendente
        };

        _pagamentoRepositoryMock
            .GetInadimplentesAsync(Arg.Any<DateTime>())
            .Returns(new[] { pagamento });

        var result = (await _pagamentoService
            .GetInadimplentesAsync())
            .ToList();

        result.Should().ContainSingle();
        result[0].Status.Should().Be(StatusPagamento.Atrasado);

        await _pagamentoRepositoryMock
            .Received(1)
            .GetInadimplentesAsync(Arg.Any<DateTime>());
    }

    [Fact]
    public async Task GetById_WithNonExistingPagamento_ShouldThrowKeyNotFoundException()
    {
        var pagamentoId = Guid.NewGuid();

        _pagamentoRepositoryMock
            .GetByIdAsync(pagamentoId)
            .Returns((Pagamento)null!);

        Func<Task> act = async () =>
            await _pagamentoService.GetByIdAsync(pagamentoId);

        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("*não foi encontrado neste Tenant*");
    }
}
