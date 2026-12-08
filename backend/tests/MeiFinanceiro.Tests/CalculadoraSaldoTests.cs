using MeiFinanceiro.Domain;
using Xunit;

namespace MeiFinanceiro.Tests;

public sealed class CalculadoraSaldoTests
{
    private static readonly Categoria Vendas = new("Vendas", TipoTransacao.Receita);
    private static readonly Categoria Aluguel = new("Aluguel", TipoTransacao.Despesa);
    private static readonly Categoria Marketing = new("Marketing", TipoTransacao.Despesa);

    // Datas fixas em novembro de 2026 (mês já encerrado): a regra de domínio
    // proíbe data futura, então usar dezembro de 2026 quebrava os testes
    // a partir do dia 9, quando 10 e 20 de dezembro ainda não chegaram.
    private static List<Transacao> TransacoesDeNovembro() =>
    [
        new Transacao("Venda 1", 1000m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), Vendas),
        new Transacao("Venda 2", 500m, TipoTransacao.Receita, new DateOnly(2026, 11, 20), Vendas),
        new Transacao("Aluguel", 800m, TipoTransacao.Despesa, new DateOnly(2026, 11, 1), Aluguel),
        new Transacao("Anúncios", 200m, TipoTransacao.Despesa, new DateOnly(2026, 11, 10), Marketing),
        // Fora do período: não deve entrar no saldo de novembro.
        new Transacao("Venda de outubro", 300m, TipoTransacao.Receita, new DateOnly(2026, 10, 15), Vendas),
    ];

    [Fact]
    public void SaldoNoPeriodo_ReceitasMenosDespesasDentroDoPeriodo()
    {
        var saldo = CalculadoraSaldo.SaldoNoPeriodo(
            TransacoesDeNovembro(), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        // (1000 + 500) - (800 + 200) = 500
        Assert.Equal(500m, saldo);
    }

    [Fact]
    public void SaldoNoPeriodo_SemTransacoesNoPeriodo_RetornaZero()
    {
        var saldo = CalculadoraSaldo.SaldoNoPeriodo(
            TransacoesDeNovembro(), new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31));

        Assert.Equal(0m, saldo);
    }

    [Fact]
    public void SaldoNoPeriodo_FimAntesDoInicio_LancaRegraNegocio()
    {
        Assert.Throws<RegraNegocioException>(() =>
            CalculadoraSaldo.SaldoNoPeriodo(
                TransacoesDeNovembro(), new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 1)));
    }

    [Fact]
    public void DespesasPorCategoria_AgrupaCorretamente()
    {
        var porCategoria = CalculadoraSaldo.DespesasPorCategoria(
            TransacoesDeNovembro(), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(2, porCategoria.Count);
        Assert.Equal(800m, porCategoria["Aluguel"]);
        Assert.Equal(200m, porCategoria["Marketing"]);
    }

    [Fact]
    public void Totais_ReceitasEDespesasSeparados()
    {
        var transacoes = TransacoesDeNovembro();
        var inicio = new DateOnly(2026, 11, 1);
        var fim = new DateOnly(2026, 11, 30);

        Assert.Equal(1500m, CalculadoraSaldo.TotalReceitas(transacoes, inicio, fim));
        Assert.Equal(1000m, CalculadoraSaldo.TotalDespesas(transacoes, inicio, fim));
    }
}
