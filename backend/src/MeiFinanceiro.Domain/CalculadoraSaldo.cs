namespace MeiFinanceiro.Domain;

/// <summary>
/// Cálculos de saldo sobre uma coleção de transações, sem depender de banco.
/// Usado pela API (dashboard) e coberto por testes de domínio.
/// </summary>
public static class CalculadoraSaldo
{
    /// <summary>Receitas menos despesas dentro do período (inclusive).</summary>
    public static decimal SaldoNoPeriodo(IEnumerable<Transacao> transacoes, DateOnly inicio, DateOnly fim)
    {
        if (fim < inicio)
        {
            throw new RegraNegocioException("A data final do período não pode ser anterior à data inicial.");
        }

        return transacoes
            .Where(t => t.Data >= inicio && t.Data <= fim)
            .Sum(t => t.ValorComSinal);
    }

    /// <summary>Total de receitas no período.</summary>
    public static decimal TotalReceitas(IEnumerable<Transacao> transacoes, DateOnly inicio, DateOnly fim) =>
        transacoes
            .Where(t => t.Tipo == TipoTransacao.Receita && t.Data >= inicio && t.Data <= fim)
            .Sum(t => t.Valor);

    /// <summary>Total de despesas no período.</summary>
    public static decimal TotalDespesas(IEnumerable<Transacao> transacoes, DateOnly inicio, DateOnly fim) =>
        transacoes
            .Where(t => t.Tipo == TipoTransacao.Despesa && t.Data >= inicio && t.Data <= fim)
            .Sum(t => t.Valor);

    /// <summary>Total de despesas agrupado por categoria no período.</summary>
    public static IReadOnlyDictionary<string, decimal> DespesasPorCategoria(
        IEnumerable<Transacao> transacoes, DateOnly inicio, DateOnly fim) =>
        transacoes
            .Where(t => t.Tipo == TipoTransacao.Despesa && t.Data >= inicio && t.Data <= fim)
            .GroupBy(t => t.Categoria?.Nome ?? "Sem categoria")
            .ToDictionary(g => g.Key, g => g.Sum(t => t.Valor));
}
