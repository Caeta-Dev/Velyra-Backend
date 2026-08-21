using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Velyra.Application.Services;
using Velyra.Domain.Entities;
using Velyra.Persistence;
using Xunit;

namespace Velyra.IntegrationTests;

public class ImportacaoFinanceiraServiceTests
{
    private AppDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private Stream CreateExcelStream(List<ExcelRowMock> rows)
    {
        var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Financeiro");

        // Adicionar cabeçalho
        worksheet.Cell(1, 1).Value = "date registro";
        worksheet.Cell(1, 2).Value = "aluno";
        worksheet.Cell(1, 3).Value = "acompanhamento";
        worksheet.Cell(1, 4).Value = "vencimento";
        worksheet.Cell(1, 5).Value = "valor";

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            int r = i + 2;
            worksheet.Cell(r, 1).Value = row.DateRegistro;
            worksheet.Cell(r, 2).Value = row.Aluno;
            worksheet.Cell(r, 3).Value = row.Acompanhamento;
            worksheet.Cell(r, 4).Value = row.Vencimento;
            worksheet.Cell(r, 5).Value = row.Valor;
        }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private class ExcelRowMock
    {
        public string DateRegistro { get; set; } = string.Empty;
        public string Aluno { get; set; } = string.Empty;
        public string Acompanhamento { get; set; } = string.Empty;
        public string Vencimento { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
    }

    [Fact]
    public void ImportarPlanilha_ComDadosValidos_DeveImportarComSucesso()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        
        // Cadastrar aluno correspondente
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Carlos Eduardo",
            Email = "carlos@exemplo.com",
            CPF = "12345678901",
            DataNascimento = new DateOnly(1995, 5, 10),
            Ativo = true
        };
        context.Alunos.Add(aluno);
        context.SaveChanges();

        var rows = new List<ExcelRowMock>
        {
            new()
            {
                DateRegistro = "2026-08-16 10:00:00",
                Aluno = "Carlos Eduardo",
                Acompanhamento = "personal",
                Vencimento = "2026-09-10",
                Valor = "150.00"
            }
        };
        
        using var excelStream = CreateExcelStream(rows);
        var service = new ImportacaoFinanceiraService(context);

        // Act
        var result = service.ImportarPlanilha(excelStream);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(0, result.DuplicateCount);
        Assert.Empty(result.ValidationErrors);

        var pagamento = context.Pagamentos.Include(p => p.Aluno).FirstOrDefault();
        Assert.NotNull(pagamento);
        Assert.Equal(aluno.Id, pagamento.AlunoId);
        Assert.Equal("Carlos Eduardo", pagamento.Aluno?.Nome);
        Assert.Equal(150.00m, pagamento.Valor);
        Assert.Equal("personal", pagamento.Acompanhamento);
        Assert.Equal(new DateTime(2026, 8, 16, 10, 0, 0), pagamento.DataRegistro);
        Assert.Equal(new DateTime(2026, 9, 10), pagamento.DataVencimento);
        Assert.Equal("PENDENTE", pagamento.Status);
    }

    [Fact]
    public void ImportarPlanilha_DeveEncontrarAlunoPorCpfEEmail_E_StatusPago()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var aluno1 = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Carlos Cpf",
            Email = "cpf@exemplo.com",
            CPF = "123.456.789-00",
            DataNascimento = new DateOnly(1995, 5, 10),
            Ativo = true
        };
        var aluno2 = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Carlos Email",
            Email = "email_teste@exemplo.com",
            CPF = "98765432100",
            DataNascimento = new DateOnly(1995, 5, 10),
            Ativo = true
        };
        context.Alunos.AddRange(aluno1, aluno2);
        context.SaveChanges();

        var rows = new List<ExcelRowMock>
        {
            new() // Encontrar por CPF e com vencimento no passado -> PAGO
            {
                DateRegistro = "2026-08-16 10:00:00",
                Aluno = "12345678900",
                Acompanhamento = "personal",
                Vencimento = "2026-08-10",
                Valor = "150.00"
            },
            new() // Encontrar por Email e com vencimento no passado -> PAGO
            {
                DateRegistro = "2026-08-16 10:00:00",
                Aluno = "email_teste@exemplo.com",
                Acompanhamento = "consultoria",
                Vencimento = "2026-08-01",
                Valor = "250.00"
            }
        };

        using var excelStream = CreateExcelStream(rows);
        var service = new ImportacaoFinanceiraService(context);

        // Act
        var result = service.ImportarPlanilha(excelStream);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.ImportedCount);

        var pagamentos = context.Pagamentos.OrderBy(p => p.Valor).ToList();
        Assert.Equal(aluno1.Id, pagamentos[0].AlunoId);
        Assert.Equal("PAGO", pagamentos[0].Status);

        Assert.Equal(aluno2.Id, pagamentos[1].AlunoId);
        Assert.Equal("PAGO", pagamentos[1].Status);
    }

    [Fact]
    public void ImportarPlanilha_AlunoNaoExistente_DeveRetornarErroDeValidacao()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var rows = new List<ExcelRowMock>
        {
            new()
            {
                DateRegistro = "2026-08-16 10:00:00",
                Aluno = "Aluno Inexistente",
                Acompanhamento = "consultoria",
                Vencimento = "2026-09-10",
                Valor = "99.90"
            }
        };

        using var excelStream = CreateExcelStream(rows);
        var service = new ImportacaoFinanceiraService(context);

        // Act
        var result = service.ImportarPlanilha(excelStream);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(0, result.ImportedCount);
        Assert.Contains("não encontrado por Nome, CPF ou Email.", result.ValidationErrors[0]);
    }

    [Fact]
    public void ImportarPlanilha_ComDadosDuplicados_DeveIgnorarDuplicados()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Maria Santos",
            Email = "maria@exemplo.com",
            CPF = "98765432109",
            DataNascimento = new DateOnly(1998, 2, 20),
            Ativo = true
        };
        context.Alunos.Add(aluno);
        context.SaveChanges();

        // 1. Inserir um pagamento já existente no banco de dados
        var pagamentoExistente = new Pagamento
        {
            Id = Guid.NewGuid(),
            AlunoId = aluno.Id,
            Valor = 200.00m,
            DataPagamento = new DateTime(2026, 8, 15, 9, 0, 0),
            DataRegistro = new DateTime(2026, 8, 15, 9, 0, 0),
            DataVencimento = new DateTime(2026, 9, 15),
            Acompanhamento = "personal",
            Status = "Pago",
            MetodoPagamento = "Outro"
        };
        context.Pagamentos.Add(pagamentoExistente);
        context.SaveChanges();

        // 2. Planilha contém:
        // - Um registro igual ao que já está no banco de dados (deve ser ignorado)
        // - Dois registros novos idênticos entre si na mesma planilha (o primeiro deve ser importado, o segundo ignorado)
        // - Um registro válido e não duplicado (deve ser importado)
        var rows = new List<ExcelRowMock>
        {
            new() // Igual ao banco de dados
            {
                DateRegistro = "2026-08-15 09:00:00",
                Aluno = "Maria Santos",
                Acompanhamento = "personal",
                Vencimento = "2026-09-15",
                Valor = "200.00"
            },
            new() // Novo 1
            {
                DateRegistro = "2026-08-16 11:00:00",
                Aluno = "Maria Santos",
                Acompanhamento = "consultoria",
                Vencimento = "2026-09-16",
                Valor = "120.00"
            },
            new() // Novo 2 (Duplicado de Novo 1 na planilha)
            {
                DateRegistro = "2026-08-16 11:00:00",
                Aluno = "Maria Santos",
                Acompanhamento = "consultoria",
                Vencimento = "2026-09-16",
                Valor = "120.00"
            },
            new() // Novo válido diferente
            {
                DateRegistro = "2026-08-16 12:00:00",
                Aluno = "Maria Santos",
                Acompanhamento = "personal",
                Vencimento = "2026-09-16",
                Valor = "130.00"
            }
        };

        using var excelStream = CreateExcelStream(rows);
        var service = new ImportacaoFinanceiraService(context);

        // Act
        var result = service.ImportarPlanilha(excelStream);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(2, result.ImportedCount); // Novo 1 e Novo válido diferente
        Assert.Equal(2, result.DuplicateCount); // Igual ao banco e Novo 2 (duplicado na planilha)
        Assert.Equal(3, context.Pagamentos.Count()); // 1 pré-existente + 2 importados
    }

    [Fact]
    public void ImportarPlanilha_ValorInvalidoOuNegativo_DeveRetornarErroDeValidacao()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var aluno = new Aluno
        {
            Id = Guid.NewGuid(),
            Nome = "Rodrigo Lima",
            Email = "rodrigo@exemplo.com",
            CPF = "11122233344",
            DataNascimento = new DateOnly(1990, 1, 1),
            Ativo = true
        };
        context.Alunos.Add(aluno);
        context.SaveChanges();

        var rows = new List<ExcelRowMock>
        {
            new()
            {
                DateRegistro = "2026-08-16 10:00:00",
                Aluno = "Rodrigo Lima",
                Acompanhamento = "personal",
                Vencimento = "2026-09-10",
                Valor = "-50.00" // Valor negativo
            }
        };

        using var excelStream = CreateExcelStream(rows);
        var service = new ImportacaoFinanceiraService(context);

        // Act
        var result = service.ImportarPlanilha(excelStream);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(0, result.ImportedCount);
        Assert.Contains("Valor inválido ou não positivo", result.ValidationErrors[0]);
    }
}
