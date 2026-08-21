using System;
using Velyra.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace Velyra.UnitTests;

public class AlunoTests
{
    [Fact]
    public void Aluno_InstanciarNovo_DeveTerValoresPadraoCorretos()
    {
        // Arrange & Act
        var aluno = new Aluno();

        // Assert
        aluno.Ativo.Should().BeTrue();
        aluno.DataCadastro.Should().NotBe(default(DateTime));
        aluno.Nome.Should().BeEmpty();
        aluno.Email.Should().BeEmpty();
        aluno.CPF.Should().BeEmpty();
    }
}
