using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using NSubstitute;
using Xunit;
using Velyra.Application.DTOs;
using Velyra.Application.Services;
using Velyra.Domain.Entities;
using Velyra.Domain.Exceptions;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.UnitTests;

public class AlunoServiceTests
{
    private readonly IAlunoRepository _alunoRepositoryMock;
    private readonly IPlanoRepository _planoRepositoryMock;
    private readonly ITenantProvider _tenantProviderMock;
    private readonly AlunoService _alunoService;
    private readonly Guid _tenantId = Guid.NewGuid();

    public AlunoServiceTests()
    {
        _alunoRepositoryMock = Substitute.For<IAlunoRepository>();
        _planoRepositoryMock = Substitute.For<IPlanoRepository>();
        _tenantProviderMock = Substitute.For<ITenantProvider>();
        
        _tenantProviderMock.GetTenantId().Returns(_tenantId);

        _alunoService = new AlunoService(
            _alunoRepositoryMock,
            _planoRepositoryMock,
            _tenantProviderMock);
    }

    [Fact]
    public async Task CreateAluno_WithValidData_ShouldCreateAndReturnAluno()
    {
        // Arrange
        var dto = new CreateAlunoDto
        {
            Nome = "Pedro Aluno",
            Email = "pedro@email.com",
            CPF = "05391510929", // CPF matematicamente válido
            DataNascimento = new DateOnly(2000, 1, 1)
        };

        _alunoRepositoryMock.ExistsByCpfAsync(dto.CPF).Returns(false);

        // Act
        var result = await _alunoService.CreateAlunoAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Nome.Should().Be(dto.Nome);
        result.CPF.Should().Be(dto.CPF);
        result.TenantId.Should().Be(_tenantId);
        await _alunoRepositoryMock.Received(1).AddAsync(Arg.Any<Aluno>());
        await _alunoRepositoryMock.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task CreateAluno_WithInvalidCpf_ShouldThrowArgumentException()
    {
        // Arrange
        var dto = new CreateAlunoDto
        {
            Nome = "Pedro Aluno",
            Email = "pedro@email.com",
            CPF = "12345678901", // CPF matematicamente inválido
            DataNascimento = new DateOnly(2000, 1, 1)
        };

        // Act
        Func<Task> act = async () => await _alunoService.CreateAlunoAsync(dto);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("O CPF informado é inválido.");
        await _alunoRepositoryMock.DidNotReceive().AddAsync(Arg.Any<Aluno>());
    }

    [Fact]
    public async Task CreateAluno_WithDuplicateCpfInSameTenant_ShouldThrowCpfDuplicateException()
    {
        // Arrange
        var dto = new CreateAlunoDto
        {
            Nome = "Pedro Aluno",
            Email = "pedro@email.com",
            CPF = "05391510929", // CPF válido
            DataNascimento = new DateOnly(2000, 1, 1)
        };

        _alunoRepositoryMock.ExistsByCpfAsync(dto.CPF).Returns(true);

        // Act
        Func<Task> act = async () => await _alunoService.CreateAlunoAsync(dto);

        // Assert
        await act.Should().ThrowAsync<CpfDuplicateException>()
            .WithMessage("O CPF informado já está cadastrado para este Tenant.");
        await _alunoRepositoryMock.DidNotReceive().AddAsync(Arg.Any<Aluno>());
    }

    [Fact]
    public async Task UpdateStatus_WithValidActiveStatus_ShouldUpdateEntity()
    {
        // Arrange
        var alunoId = Guid.NewGuid();
        var aluno = new Aluno
        {
            Id = alunoId,
            TenantId = _tenantId,
            Nome = "Pedro Aluno",
            Ativo = false
        };

        _alunoRepositoryMock.GetByIdAsync(alunoId).Returns(aluno);

        // Act
        var result = await _alunoService.UpdateStatusAsync(alunoId, "Ativo");

        // Assert
        result.Should().BeTrue();
        aluno.Ativo.Should().BeTrue();
        _alunoRepositoryMock.Received(1).Update(aluno);
        await _alunoRepositoryMock.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateStatus_WithValidInactiveStatus_ShouldUpdateEntity()
    {
        // Arrange
        var alunoId = Guid.NewGuid();
        var aluno = new Aluno
        {
            Id = alunoId,
            TenantId = _tenantId,
            Nome = "Pedro Aluno",
            Ativo = true
        };

        _alunoRepositoryMock.GetByIdAsync(alunoId).Returns(aluno);

        // Act
        var result = await _alunoService.UpdateStatusAsync(alunoId, "Inativo");

        // Assert
        result.Should().BeTrue();
        aluno.Ativo.Should().BeFalse();
        _alunoRepositoryMock.Received(1).Update(aluno);
        await _alunoRepositoryMock.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task UpdateStatus_WithInvalidStatus_ShouldThrowArgumentException()
    {
        // Arrange
        var alunoId = Guid.NewGuid();

        // Act
        Func<Task> act = async () => await _alunoService.UpdateStatusAsync(alunoId, "Inexistente");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("Status inválido. Permitidos: 'Ativo' ou 'Inativo'.");
    }

    [Fact]
    public async Task UpdateStatus_WithNonExistentAluno_ShouldThrowKeyNotFoundException()
    {
        // Arrange
        var alunoId = Guid.NewGuid();
        _alunoRepositoryMock.GetByIdAsync(alunoId).Returns((Aluno)null!);

        // Act
        Func<Task> act = async () => await _alunoService.UpdateStatusAsync(alunoId, "Ativo");

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("O aluno informado não foi encontrado neste Tenant.");
    }
}
