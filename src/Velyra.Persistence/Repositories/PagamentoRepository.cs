using Microsoft.EntityFrameworkCore;
using Velyra.Domain.Entities;
using Velyra.Domain.Interfaces;
using Velyra.Domain.Repositories;

namespace Velyra.Persistence.Repositories;

public class PagamentoRepository : IPagamentoRepository
{
    private readonly AppDbContext _context;
    private readonly ITenantProvider _tenantProvider;

    public PagamentoRepository(
        AppDbContext context,
        ITenantProvider tenantProvider)
    {
        _context = context
            ?? throw new ArgumentNullException(nameof(context));

        _tenantProvider = tenantProvider
            ?? throw new ArgumentNullException(nameof(tenantProvider));
    }

    public async Task<Pagamento?> GetByIdAsync(Guid id)
    {
        var tenantId = _tenantProvider.GetTenantId();

        return await _context.Pagamentos
            .Include(p => p.Aluno)
            .FirstOrDefaultAsync(p =>
                p.Id == id &&
                p.Aluno != null &&
                p.Aluno.TenantId == tenantId);
    }

    public async Task<IEnumerable<Pagamento>> GetAllAsync()
    {
        var tenantId = _tenantProvider.GetTenantId();

        return await _context.Pagamentos
            .Include(p => p.Aluno)
            .Where(p =>
                p.Aluno != null &&
                p.Aluno.TenantId == tenantId)
            .OrderByDescending(p => p.DataVencimento)
            .ToListAsync();
    }

    public async Task<IEnumerable<Pagamento>> GetInadimplentesAsync(
        DateTime dataReferencia)
    {
        var tenantId = _tenantProvider.GetTenantId();

        return await _context.Pagamentos
            .Include(p => p.Aluno)
            .Where(p =>
                p.Aluno != null &&
                p.Aluno.TenantId == tenantId &&
                p.Status == StatusPagamento.Pendente &&
                p.DataVencimento < dataReferencia)
            .OrderBy(p => p.DataVencimento)
            .ToListAsync();
    }

    public async Task AddAsync(Pagamento pagamento)
    {
        await _context.Pagamentos.AddAsync(pagamento);
    }

    public async Task<bool> TryBaixarAsync(Pagamento pagamento)
    {
        var tenantId = _tenantProvider.GetTenantId();
        var affectedRows = await _context.Pagamentos
            .Where(p =>
                p.Id == pagamento.Id &&
                p.Status == StatusPagamento.Pendente &&
                p.Aluno != null &&
                p.Aluno.TenantId == tenantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Status, pagamento.Status)
                .SetProperty(p => p.MetodoPagamento, pagamento.MetodoPagamento)
                .SetProperty(p => p.DataPagamento, pagamento.DataPagamento)
                .SetProperty(p => p.Acompanhamento, pagamento.Acompanhamento));

        return affectedRows == 1;
    }

    public void Update(Pagamento pagamento)
    {
        _context.Pagamentos.Update(pagamento);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}