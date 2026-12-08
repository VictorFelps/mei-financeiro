using MeiFinanceiro.Domain;
using Xunit;

namespace MeiFinanceiro.Tests;

/// <summary>
/// Testes do parse e da detecção de duplicadas da importação de CSV.
/// Tudo em memória, sem banco: ImportacaoCsv é lógica pura de domínio.
/// </summary>
public sealed class ImportacaoCsvTests
{
    private const string Cabecalho = "descricao;valor;tipo;data;categoria";

    private static readonly Categoria Vendas = new("Vendas", TipoTransacao.Receita);
    private static readonly Categoria Aluguel = new("Aluguel", TipoTransacao.Despesa);

    [Fact]
    public void Ler_CsvValido_RetornaLinhas()
    {
        var csv = Cabecalho + "\n"
            + "Venda de bolo;150,00;Receita;05/11/2026;Vendas\n"
            + "Aluguel da loja;800,00;Despesa;01/11/2026;Aluguel";

        var linhas = ImportacaoCsv.Ler(csv);

        Assert.Equal(2, linhas.Count);
        Assert.All(linhas, l => Assert.True(l.Valida));
        Assert.Equal("Venda de bolo", linhas[0].Linha!.Descricao);
        Assert.Equal(150m, linhas[0].Linha!.Valor);
        Assert.Equal(TipoTransacao.Receita, linhas[0].Linha!.Tipo);
        Assert.Equal(new DateOnly(2026, 11, 5), linhas[0].Linha!.Data);
        Assert.Equal("Vendas", linhas[0].Linha!.CategoriaNome);
    }

    [Fact]
    public void Ler_SeparadorVirgulaEDataIso_Aceita()
    {
        var csv = "descricao,valor,tipo,data,categoria\n"
            + "Venda,150.00,receita,2026-11-05,Vendas";

        var linhas = ImportacaoCsv.Ler(csv);

        Assert.Single(linhas);
        Assert.True(linhas[0].Valida);
        Assert.Equal(150m, linhas[0].Linha!.Valor);
        Assert.Equal(TipoTransacao.Receita, linhas[0].Linha!.Tipo);
    }

    [Fact]
    public void Ler_ValorComMilhares_Aceita()
    {
        var linhas = ImportacaoCsv.Ler(Cabecalho + "\nVenda grande;1.234,56;Receita;05/11/2026;Vendas");

        Assert.Single(linhas);
        Assert.True(linhas[0].Valida);
        Assert.Equal(1234.56m, linhas[0].Linha!.Valor);
    }

    [Fact]
    public void Ler_SemCabecalho_AssumeOrdemDasColunas()
    {
        var linhas = ImportacaoCsv.Ler("Venda de bolo;150,00;Receita;05/11/2026;Vendas");

        Assert.Single(linhas);
        Assert.True(linhas[0].Valida);
    }

    [Fact]
    public void Ler_LinhasInvalidas_RetornamErroSemQuebrarAsOutras()
    {
        var csv = Cabecalho + "\n"
            + "Venda de bolo;150,00;Receita;05/11/2026;Vendas\n"
            + "Sem valor;0;Receita;05/11/2026;Vendas\n"
            + "Tipo errado;100;Foo;05/11/2026;Vendas\n"
            + "Data errada;100;Receita;32/13/2026;Vendas\n"
            + "Só três colunas;100;Receita";

        var linhas = ImportacaoCsv.Ler(csv);

        Assert.Equal(5, linhas.Count);
        Assert.True(linhas[0].Valida);
        Assert.False(linhas[1].Valida);
        Assert.Contains("valor", linhas[1].Erro, StringComparison.OrdinalIgnoreCase);
        Assert.False(linhas[2].Valida);
        Assert.Contains("Tipo", linhas[2].Erro);
        Assert.False(linhas[3].Valida);
        Assert.Contains("Data", linhas[3].Erro);
        Assert.False(linhas[4].Valida);
    }

    [Fact]
    public void Ler_CabecalhoErrado_LancaRegraNegocio()
    {
        var excecao = Assert.Throws<RegraNegocioException>(() =>
            ImportacaoCsv.Ler("descricao;valor;tipo\nVenda;100;Receita"));

        Assert.Contains("descricao;valor;tipo;data;categoria", excecao.Message);
    }

    [Fact]
    public void Ler_CsvVazio_LancaRegraNegocio()
    {
        Assert.Throws<RegraNegocioException>(() => ImportacaoCsv.Ler("   "));
    }

    [Fact]
    public void Classificar_DuplicadaExistente_MarcaDuplicada()
    {
        var existentes = new[]
        {
            new Transacao("Venda de bolo", 150m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), Vendas),
        };
        var linhas = new[]
        {
            new LinhaExtrato("venda de bolo", 150m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), "Vendas"),
            new LinhaExtrato("Venda nova", 200m, TipoTransacao.Receita, new DateOnly(2026, 11, 6), "Vendas"),
        };

        var classificadas = ImportacaoCsv.Classificar(linhas, existentes);

        Assert.Equal(StatusImportacao.Duplicada, classificadas[0].Status);
        Assert.Contains("Já existe", classificadas[0].Motivo);
        Assert.Equal(StatusImportacao.Importar, classificadas[1].Status);
    }

    [Fact]
    public void Classificar_MesmoValorComEscalaDiferente_MarcaDuplicada()
    {
        // Regressão: 150m (escala 0, como vem do JSON) e 150,00m (escala 2,
        // como vem do CSV) são o mesmo valor e precisam gerar a mesma chave.
        var existentes = new[]
        {
            new Transacao("Venda de bolo", 150m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), Vendas),
        };
        var linhas = new[]
        {
            new LinhaExtrato("Venda de bolo", 150.00m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), "Vendas"),
        };

        var classificadas = ImportacaoCsv.Classificar(linhas, existentes);

        Assert.Equal(StatusImportacao.Duplicada, classificadas[0].Status);
    }

    [Fact]
    public void Classificar_DuplicadaDentroDoArquivo_MarcaSegundaComoDuplicada()
    {
        var linhas = new[]
        {
            new LinhaExtrato("Aluguel", 800m, TipoTransacao.Despesa, new DateOnly(2026, 11, 1), "Aluguel"),
            new LinhaExtrato("Aluguel", 800m, TipoTransacao.Despesa, new DateOnly(2026, 11, 1), "Aluguel"),
        };

        var classificadas = ImportacaoCsv.Classificar(linhas, []);

        Assert.Equal(StatusImportacao.Importar, classificadas[0].Status);
        Assert.Equal(StatusImportacao.Duplicada, classificadas[1].Status);
    }

    [Fact]
    public void Classificar_MesmaDescricaoValorDiferente_NaoEhDuplicada()
    {
        var existentes = new[]
        {
            new Transacao("Venda de bolo", 150m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), Vendas),
        };
        var linhas = new[]
        {
            new LinhaExtrato("Venda de bolo", 200m, TipoTransacao.Receita, new DateOnly(2026, 11, 5), "Vendas"),
        };

        var classificadas = ImportacaoCsv.Classificar(linhas, existentes);

        Assert.Equal(StatusImportacao.Importar, classificadas[0].Status);
    }
}
