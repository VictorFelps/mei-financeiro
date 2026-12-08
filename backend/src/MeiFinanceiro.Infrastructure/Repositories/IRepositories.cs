using MeiFinanceiro.Domain;

namespace MeiFinanceiro.Infrastructure.Repositories;

public interface ITransacaoRepository
{
    Task<List<Transacao>> ListarAsync(DateOnly? inicio, DateOnly? fim, int? categoriaId, CancellationToken ct = default, TipoTransacao? tipo = null);
    Task<Transacao?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task AdicionarAsync(Transacao transacao, CancellationToken ct = default);
    Task SalvarAsync(CancellationToken ct = default);
    Task RemoverAsync(Transacao transacao, CancellationToken ct = default);
}

public interface ICategoriaRepository
{
    Task<List<Categoria>> ListarAsync(TipoTransacao? tipo, CancellationToken ct = default);
    Task<Categoria?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task AdicionarAsync(Categoria categoria, CancellationToken ct = default);
    Task SalvarAsync(CancellationToken ct = default);
    Task RemoverAsync(Categoria categoria, CancellationToken ct = default);
    Task<bool> ExisteTransacaoUsandoAsync(int categoriaId, CancellationToken ct = default);
}
