using MeiFinanceiro.Domain;
using Xunit;

namespace MeiFinanceiro.Tests;

public sealed class TransacaoTests
{
    private static readonly Categoria Vendas = new("Vendas", TipoTransacao.Receita);
    private static readonly Categoria Aluguel = new("Aluguel", TipoTransacao.Despesa);

    [Fact]
    public void Criar_ReceitaValida_ValorComSinalEhPositivo()
    {
        var transacao = new Transacao("Venda de bolo", 150m, TipoTransacao.Receita, new DateOnly(2026, 12, 1), Vendas);

        Assert.Equal(150m, transacao.ValorComSinal);
        Assert.Equal(TipoTransacao.Receita, transacao.Tipo);
    }

    [Fact]
    public void Criar_DespesaValida_ValorComSinalEhNegativo()
    {
        var transacao = new Transacao("Aluguel da loja", 800m, TipoTransacao.Despesa, new DateOnly(2026, 12, 1), Aluguel);

        Assert.Equal(-800m, transacao.ValorComSinal);
    }

    [Fact]
    public void Criar_ValorZeroOuNegativo_LancaRegraNegocio()
    {
        Assert.Throws<RegraNegocioException>(() =>
            new Transacao("Venda", 0m, TipoTransacao.Receita, new DateOnly(2026, 12, 1), Vendas));

        Assert.Throws<RegraNegocioException>(() =>
            new Transacao("Venda", -50m, TipoTransacao.Receita, new DateOnly(2026, 12, 1), Vendas));
    }

    [Fact]
    public void Criar_CategoriaDeTipoDiferente_LancaRegraNegocio()
    {
        // Categoria "Aluguel" é de despesa; a transação é de receita.
        var excecao = Assert.Throws<RegraNegocioException>(() =>
            new Transacao("Venda", 100m, TipoTransacao.Receita, new DateOnly(2026, 12, 1), Aluguel));

        Assert.Contains("Aluguel", excecao.Message);
    }

    [Fact]
    public void Criar_DataFutura_LancaRegraNegocio()
    {
        var amanha = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

        Assert.Throws<RegraNegocioException>(() =>
            new Transacao("Venda", 100m, TipoTransacao.Receita, amanha, Vendas));
    }

    [Fact]
    public void Criar_DescricaoVazia_LancaRegraNegocio()
    {
        Assert.Throws<RegraNegocioException>(() =>
            new Transacao("   ", 100m, TipoTransacao.Receita, new DateOnly(2026, 12, 1), Vendas));
    }
}
