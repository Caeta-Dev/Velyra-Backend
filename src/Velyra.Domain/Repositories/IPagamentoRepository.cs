using Velyra.Domain.Entities;

namespace Velyra.Domain.Repositories;

public interface IPagamentoRepository
{
    Task<Pagamento?> GetByIdAsync(Guid id);
    Task<IEnumerable<Pagamento>> GetAllAsync();
    Task<IEnumerable<Pagamento>> GetInadimplentesAsync(DateTime dataReferencia);
    Task AddAsync(Pagamento pagamento);
    Task<bool> TryBaixarAsync(Pagamento pagamento);
    void Update(Pagamento pagamento);
    Task SaveChangesAsync();
}