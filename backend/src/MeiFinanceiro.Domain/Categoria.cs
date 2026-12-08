namespace MeiFinanceiro.Domain;

/// <summary>
/// Categoria de uma transação (ex.: "Vendas", "Aluguel", "Marketing").
/// Cada categoria pertence a um único tipo: Receita ou Despesa.
/// </summary>
public sealed class Categoria
{
    public int Id { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public TipoTransacao Tipo { get; private set; }

    // Construtor exigido pelo EF Core.
    private Categoria()
    {
    }

    public Categoria(string nome, TipoTransacao tipo)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new RegraNegocioException("O nome da categoria é obrigatório.");
        }

        if (nome.Trim().Length > 100)
        {
            throw new RegraNegocioException("O nome da categoria deve ter no máximo 100 caracteres.");
        }

        Nome = nome.Trim();
        Tipo = tipo;
    }

    public void Renomear(string novoNome)
    {
        if (string.IsNullOrWhiteSpace(novoNome))
        {
            throw new RegraNegocioException("O nome da categoria é obrigatório.");
        }

        Nome = novoNome.Trim();
    }
}
