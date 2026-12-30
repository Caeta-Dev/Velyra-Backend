using System;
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

public class AlunoUpdateServiceTests
{
    private readonly IAlunoRepository _alunos = Substitute.For<IAlunoRepository>();
    private readonly IPlanoRepository _planos = Substitute.For<IPlanoRepository>();
    private readonly AlunoService _service;

    public AlunoUpdateServiceTests()
    {
        var tenant = Guid.NewGuid();
        var provider = Substitute.For<ITenantProvider>();
        provider.GetTenantId().Returns(tenant);
        _service = new AlunoService(_alunos, _planos, provider);
    }

    [Fact]
    public async Task Update_WithInvalidCpf_DoesNotPersist()
    {
        var id = Guid.NewGuid();
        _alunos.GetByIdAsync(id).Returns(new Aluno { Id = id, CPF = "05391510929" });
        var act = () => _service.UpdateAlunoAsync(id, Input(cpf: "12345678901"));
        await act.Should().ThrowAsync<ArgumentException>();
        _alunos.DidNotReceive().Update(Arg.Any<Aluno>());
        await _alunos.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Update_WithDuplicateCpf_DoesNotPersist()
    {
        var id = Guid.NewGuid();
        _alunos.GetByIdAsync(id).Returns(new Aluno { Id = id, CPF = "05391510929" });
        _alunos.ExistsByCpfAsync("30030030030").Returns(true);
        var act = () => _service.UpdateAlunoAsync(id, Input(cpf: "30030030030"));
        await act.Should().ThrowAsync<CpfDuplicateException>();
        _alunos.DidNotReceive().Update(Arg.Any<Aluno>());
        await _alunos.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Update_WithPlanOutsideTenant_DoesNotPersist()
    {
        var id = Guid.NewGuid();
        var planId = Guid.NewGuid();
        _alunos.GetByIdAsync(id).Returns(new Aluno { Id = id, CPF = "05391510929" });
        _planos.GetByIdAsync(planId).Returns((Plano)null!);
        var act = () => _service.UpdateAlunoAsync(id, Input(planId: planId));
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _alunos.DidNotReceive().Update(Arg.Any<Aluno>());
        await _alunos.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Update_WithMissingPlan_DoesNotPersist()
    {
        var id = Guid.NewGuid();
        var missingPlan = Guid.NewGuid();
        _alunos.GetByIdAsync(id).Returns(new Aluno { Id = id, CPF = "05391510929" });
        _planos.GetByIdAsync(missingPlan).Returns((Plano)null!);
        var act = () => _service.UpdateAlunoAsync(id, Input(planId: missingPlan));
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _alunos.DidNotReceive().Update(Arg.Any<Aluno>());
        await _alunos.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task Update_MissingAluno_ThrowsWithoutPersisting()
    {
        var id = Guid.NewGuid();
        _alunos.GetByIdAsync(id).Returns((Aluno)null!);
        var act = () => _service.UpdateAlunoAsync(id, Input());
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _alunos.DidNotReceive().Update(Arg.Any<Aluno>());
        await _alunos.DidNotReceive().SaveChangesAsync();
    }

    private static UpdateAlunoDto Input(string cpf = "05391510929", Guid? planId = null) => new()
    {
        Nome = "Aluno atualizado", Email = "aluno@example.com", CPF = cpf,
        DataNascimento = new DateOnly(2000, 1, 1), PlanoId = planId,
    };
}
