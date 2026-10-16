using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using NSubstitute;
using Xunit;
using Velyra.Application.DTOs;
using Velyra.Application.Services;
using Velyra.Domain.Entities;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.UnitTests;

public class PlanoServiceTests
{
    private readonly IPlanoRepository _planoRepositoryMock;
    private readonly ITenantProvider _tenantProviderMock;
    private readonly PlanoService _planoService;
    private readonly Guid _tenantId = Guid.NewGuid();

    public PlanoServiceTests()
    {
        _planoRepositoryMock = Substitute.For<IPlanoRepository>();
        _tenantProviderMock = Substitute.For<ITenantProvider>();

        _tenantProviderMock.GetTenantId().Returns(_tenantId);

        _planoService = new PlanoService(
            _planoRepositoryMock,
            _tenantProviderMock);
    }

    [Fact]
    public async Task CreatePlano_WithValidData_ShouldCreatePlanoWithCurrentTenant()
    {
        // Arrange
        var dto = new CreatePlanoDto
        {
            Nome = "Plano Fight",
            Descricao = "Plano mensal",
            Valor = 150m,
            DuracaoMeses = 1
        };

        Plano? planoCriado = null;

        _planoRepositoryMock
            .AddAsync(Arg.Do<Plano>(p => planoCriado = p))
            .Returns(Task.CompletedTask);

        var result = await _planoService.CreateAsync(dto);

        result.Should().NotBeNull();
        result.Nome.Should().Be(dto.Nome);
        result.Descricao.Should().Be(dto.Descricao);
        result.Valor.Should().Be(dto.Valor);
        result.DuracaoMeses.Should().Be(dto.DuracaoMeses);
        result.Ativo.Should().BeTrue();

        planoCriado.Should().NotBeNull();
        planoCriado!.TenantId.Should().Be(_tenantId);

        await _planoRepositoryMock
            .Received(1)
            .AddAsync(Arg.Any<Plano>());

        await _planoRepositoryMock
            .Received(1)
            .SaveChangesAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreatePlano_WithInvalidValue_ShouldThrowArgumentException(decimal valor)
    {
        var dto = new CreatePlanoDto
        {
            Nome = "Plano inválido",
            Descricao = "Teste",
            Valor = valor,
            DuracaoMeses = 1
        };

        Func<Task> act = async () => await _planoService.CreateAsync(dto);

        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*valor do plano deve ser maior que zero*");

        await _planoRepositoryMock
            .DidNotReceive()
            .AddAsync(Arg.Any<Plano>());
    }

    [Fact]
    public async Task GetById_WithExistingPlano_ShouldReturnPlano()
    {
        var planoId = Guid.NewGuid();

        var plano = new Plano
        {
            Id = planoId,
            TenantId = _tenantId,
            Nome = "Plano Premium",
            Descricao = "Teste",
            Valor = 250m,
            DuracaoMeses = 1,
            Ativo = true
        };

        _planoRepositoryMock
            .GetByIdAsync(planoId)
            .Returns(plano);

        var result = await _planoService.GetByIdAsync(planoId);

        result.Id.Should().Be(planoId);
        result.Nome.Should().Be(plano.Nome);
        result.Valor.Should().Be(plano.Valor);
    }

    [Fact]
    public async Task GetById_WithNonExistingPlano_ShouldThrowKeyNotFoundException()
    {
        var planoId = Guid.NewGuid();

        _planoRepositoryMock
            .GetByIdAsync(planoId)
            .Returns((Plano)null!);

        Func<Task> act = async () => await _planoService.GetByIdAsync(planoId);

        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("O plano informado não foi encontrado.");
    }

    [Fact]
    public async Task GetAll_ShouldReturnMappedPlanos()
    {
        // Arrange
        var planos = new[]
        {
            new Plano
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Nome = "Plano A",
                Valor = 100m,
                DuracaoMeses = 1,
                Ativo = true
            },
            new Plano
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                Nome = "Plano B",
                Valor = 200m,
                DuracaoMeses = 1,
                Ativo = true
            }
        };

        _planoRepositoryMock
            .GetAllAsync()
            .Returns(planos);

        var result = (await _planoService.GetAllAsync()).ToList();

        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Nome == "Plano A");
        result.Should().Contain(p => p.Nome == "Plano B");
    }

    [Fact]
    public async Task UpdatePlano_WithValidData_ShouldUpdateAndSave()
    {
        // Arrange
        var planoId = Guid.NewGuid();

        var plano = new Plano
        {
            Id = planoId,
            TenantId = _tenantId,
            Nome = "Plano Antigo",
            Descricao = "Antigo",
            Valor = 100m,
            DuracaoMeses = 1,
            Ativo = true
        };

        var dto = new UpdatePlanoDto
        {
            Nome = "Plano Atualizado",
            Descricao = "Atualizado",
            Valor = 180m,
            DuracaoMeses = 2,
            Ativo = false
        };

        _planoRepositoryMock
            .GetByIdAsync(planoId)
            .Returns(plano);

        // Act
        await _planoService.UpdateAsync(planoId, dto);

        // Assert
        plano.Nome.Should().Be(dto.Nome);
        plano.Descricao.Should().Be(dto.Descricao);
        plano.Valor.Should().Be(dto.Valor);
        plano.DuracaoMeses.Should().Be(dto.DuracaoMeses);
        plano.Ativo.Should().BeFalse();

        _planoRepositoryMock
            .Received(1)
            .Update(plano);

        await _planoRepositoryMock
            .Received(1)
            .SaveChangesAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task UpdatePlano_WithInvalidValue_ShouldThrowArgumentException(decimal valor)
    {
        // Arrange
        var dto = new UpdatePlanoDto
        {
            Nome = "Plano",
            Valor = valor,
            DuracaoMeses = 1,
            Ativo = true
        };

        // Act
        Func<Task> act = async () =>
            await _planoService.UpdateAsync(Guid.NewGuid(), dto);

        // Assert
        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("*valor do plano deve ser maior que zero*");

        _planoRepositoryMock
            .DidNotReceive()
            .Update(Arg.Any<Plano>());
    }

    [Fact]
    public async Task DeletePlano_WithExistingPlano_ShouldDeleteAndSave()
    {
        // Arrange
        var planoId = Guid.NewGuid();

        var plano = new Plano
        {
            Id = planoId,
            TenantId = _tenantId,
            Nome = "Plano para excluir",
            Valor = 100m
        };

        _planoRepositoryMock
            .GetByIdAsync(planoId)
            .Returns(plano);

        // Act
        await _planoService.DeleteAsync(planoId);

        // Assert
        _planoRepositoryMock
            .Received(1)
            .Delete(plano);

        await _planoRepositoryMock
            .Received(1)
            .SaveChangesAsync();
    }

    [Fact]
    public async Task DeletePlano_WithNonExistingPlano_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var planoId = Guid.NewGuid();

        _planoRepositoryMock
            .GetByIdAsync(planoId)
            .Returns((Plano)null!);

        // Act
        Func<Task> act = async () => await _planoService.DeleteAsync(planoId);

        // Assert
        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("O plano informado não foi encontrado.");

        _planoRepositoryMock
            .DidNotReceive()
            .Delete(Arg.Any<Plano>());
    }
}