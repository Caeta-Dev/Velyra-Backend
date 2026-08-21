using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Persistence;

namespace Velyra.Application.Services;

public class ImportacaoFinanceiraResult
{
    public bool Success { get; set; }
    public int ImportedCount { get; set; }
    public int DuplicateCount { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
}

public class ImportacaoFinanceiraService
{
    private readonly AppDbContext _context;

    public ImportacaoFinanceiraService(AppDbContext context)
    {
        _context = context;
    }

    public ImportacaoFinanceiraResult ImportarPlanilha(Stream excelStream)
    {
        var result = new ImportacaoFinanceiraResult { Success = true };

        try
        {
            using var workbook = new XLWorkbook(excelStream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
            {
                result.Success = false;
                result.ValidationErrors.Add("Nenhuma planilha encontrada no arquivo.");
                return result;
            }

            var rows = worksheet.RowsUsed().Skip(1); // Ignorar cabeçalho
            var processedRows = new List<(DateTime dateRegistro, Aluno aluno, string acompanhamento, DateTime vencimento, decimal valor)>();

            foreach (var row in rows)
            {
                var dateRegistroStr = row.Cell(1).GetString();
                var alunoIdentifier = row.Cell(2).GetString();
                var acompanhamento = row.Cell(3).GetString();
                var vencimentoStr = row.Cell(4).GetString();
                var valorStr = row.Cell(5).GetString();

                // Validar Aluno
                var cleanIdentifier = alunoIdentifier.Trim().Replace(".", "").Replace("-", "");
                var aluno = _context.Alunos.FirstOrDefault(a => 
                    a.Nome.ToLower() == alunoIdentifier.Trim().ToLower() ||
                    a.CPF.Replace(".", "").Replace("-", "") == cleanIdentifier ||
                    a.Email.ToLower() == alunoIdentifier.Trim().ToLower());

                if (aluno == null)
                {
                    result.Success = false;
                    result.ValidationErrors.Add($"Aluno '{alunoIdentifier}' não encontrado por Nome, CPF ou Email.");
                    continue;
                }

                // Validar Valor
                if (!decimal.TryParse(valorStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var valor) || valor <= 0)
                {
                    result.Success = false;
                    result.ValidationErrors.Add($"Valor inválido ou não positivo: '{valorStr}'.");
                    continue;
                }

                // Parse datas
                if (!DateTime.TryParse(dateRegistroStr, out var dateRegistro))
                {
                    dateRegistro = DateTime.UtcNow;
                }

                if (!DateTime.TryParse(vencimentoStr, out var vencimento))
                {
                    vencimento = DateTime.UtcNow.AddMonths(1);
                }

                processedRows.Add((dateRegistro, aluno!, acompanhamento, vencimento, valor));
            }

            if (!result.Success)
            {
                return result;
            }

            // Verificar duplicados
            var databasePayments = _context.Pagamentos.ToList();
            var memoryPayments = new List<Pagamento>();

            foreach (var record in processedRows)
            {
                // Verificar se o pagamento já existe no banco
                var isDuplicateInDb = databasePayments.Any(p => 
                    p.AlunoId == record.aluno.Id &&
                    Math.Abs(p.Valor - record.valor) < 0.001m &&
                    p.Acompanhamento == record.acompanhamento &&
                    p.DataVencimento == record.vencimento &&
                    p.DataRegistro == record.dateRegistro);

                // Verificar se o pagamento já existe no arquivo atual (duplicado na mesma planilha)
                var isDuplicateInMemory = memoryPayments.Any(p => 
                    p.AlunoId == record.aluno.Id &&
                    Math.Abs(p.Valor - record.valor) < 0.001m &&
                    p.Acompanhamento == record.acompanhamento &&
                    p.DataVencimento == record.vencimento &&
                    p.DataRegistro == record.dateRegistro);

                if (isDuplicateInDb || isDuplicateInMemory)
                {
                    result.DuplicateCount++;
                    continue;
                }

                var status = record.vencimento < DateTime.Now ? "PAGO" : "PENDENTE";

                var pagamento = new Pagamento
                {
                    Id = Guid.NewGuid(),
                    AlunoId = record.aluno.Id,
                    Valor = record.valor,
                    Acompanhamento = record.acompanhamento,
                    DataVencimento = record.vencimento,
                    DataRegistro = record.dateRegistro,
                    Status = status,
                    MetodoPagamento = "Outro",
                    DataPagamento = status == "PAGO" ? record.vencimento : default
                };

                memoryPayments.Add(pagamento);
                _context.Pagamentos.Add(pagamento);
                result.ImportedCount++;
            }

            _context.SaveChanges();
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ValidationErrors.Add($"Erro inesperado ao importar: {ex.Message}");
        }

        return result;
    }
}
