using MeiFinanceiro.Domain;
using Microsoft.EntityFrameworkCore;

namespace MeiFinanceiro.Infrastructure.Repositories;

public sealed class TransacaoRepository : ITransacaoRepository
{
    private readonly MeiFinanceiroDbContext _db;

    public TransacaoRepository(MeiFinanceiroDbContext db) => _db = db;

    public async Task<List<Transacao>> ListarAsync(
        DateOnly? inicio, DateOnly? fim, int? categoriaId, CancellationToken ct = default, TipoTransacao? tipo = null)
    {
        var query = _db.Transacoes
            .Include(t => t.Categoria)
            .OrderByDescending(t => t.Data)
            .ThenByDescending(t => t.Id)
            .AsQueryable();

        if (inicio.HasValue)
        {
            query = query.Where(t => t.Data >= inicio.Value);
        }

        if (fim.HasValue)
        {
            query = query.Where(t => t.Data <= fim.Value);
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(t => t.CategoriaId == categoriaId.Value);
        }

        if (tipo.HasValue)
        {
            query = query.Where(t => t.Tipo == tipo.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<Transacao?> BuscarPorIdAsync(int id, CancellationToken ct = default) =>
        await _db.Transacoes
            .Include(t => t.Categoria)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task AdicionarAsync(Transacao transacao, CancellationToken ct = default)
    {
        await _db.Transacoes.AddAsync(transacao, ct);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Persiste alterações de uma entidade já rastreada (ex.: após Atualizar).</summary>
    public async Task SalvarAsync(CancellationToken ct = default) =>
        await _db.SaveChangesAsync(ct);

    public async Task RemoverAsync(Transacao transacao, CancellationToken ct = default)
    {
        _db.Transacoes.Remove(transacao);
        await _db.SaveChangesAsync(ct);
    }
}
