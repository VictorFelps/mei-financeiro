using MeiFinanceiro.Domain;
using Microsoft.EntityFrameworkCore;

namespace MeiFinanceiro.Infrastructure.Repositories;

public sealed class CategoriaRepository : ICategoriaRepository
{
    private readonly MeiFinanceiroDbContext _db;

    public CategoriaRepository(MeiFinanceiroDbContext db) => _db = db;

    public async Task<List<Categoria>> ListarAsync(TipoTransacao? tipo, CancellationToken ct = default)
    {
        var query = _db.Categorias.OrderBy(c => c.Nome).AsQueryable();

        if (tipo.HasValue)
        {
            query = query.Where(c => c.Tipo == tipo.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<Categoria?> BuscarPorIdAsync(int id, CancellationToken ct = default) =>
        await _db.Categorias.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AdicionarAsync(Categoria categoria, CancellationToken ct = default)
    {
        await _db.Categorias.AddAsync(categoria, ct);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Persiste alterações de uma entidade já rastreada (ex.: após Renomear).</summary>
    public async Task SalvarAsync(CancellationToken ct = default) =>
        await _db.SaveChangesAsync(ct);

    public async Task RemoverAsync(Categoria categoria, CancellationToken ct = default)
    {
        _db.Categorias.Remove(categoria);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ExisteTransacaoUsandoAsync(int categoriaId, CancellationToken ct = default) =>
        await _db.Transacoes.AnyAsync(t => t.CategoriaId == categoriaId, ct);
}
