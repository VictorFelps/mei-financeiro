namespace MeiFinanceiro.Domain;

/// <summary>
/// Uma movimentação financeira do MEI: uma receita ou uma despesa,
/// sempre vinculada a uma categoria do mesmo tipo.
/// </summary>
public sealed class Transacao
{
    public int Id { get; private set; }
    public string Descricao { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }
    public TipoTransacao Tipo { get; private set; }
    public DateOnly Data { get; private set; }
    public int CategoriaId { get; private set; }
    public Categoria? Categoria { get; private set; }
    public DateTime CriadoEm { get; private set; }

    // Construtor exigido pelo EF Core.
    private Transacao()
    {
    }

    public Transacao(string descricao, decimal valor, TipoTransacao tipo, DateOnly data, Categoria categoria)
    {
        Validar(descricao, valor, data, categoria, tipo);

        Descricao = descricao.Trim();
        Valor = valor;
        Tipo = tipo;
        Data = data;
        Categoria = categoria;
        CategoriaId = categoria.Id;
        CriadoEm = DateTime.UtcNow;
    }

    /// <summary>
    /// Valor com sinal: positivo para receita, negativo para despesa.
    /// É assim que o saldo é calculado — nunca pelo sinal digitado.
    /// </summary>
    public decimal ValorComSinal => Tipo == TipoTransacao.Receita ? Valor : -Valor;

    public void Atualizar(string descricao, decimal valor, DateOnly data, Categoria categoria)
    {
        Validar(descricao, valor, data, categoria, Tipo);

        Descricao = descricao.Trim();
        Valor = valor;
        Data = data;
        Categoria = categoria;
        CategoriaId = categoria.Id;
    }

    private static void Validar(string descricao, decimal valor, DateOnly data, Categoria categoria, TipoTransacao tipo)
    {
        if (string.IsNullOrWhiteSpace(descricao))
        {
            throw new RegraNegocioException("A descrição da transação é obrigatória.");
        }

        if (descricao.Trim().Length > 200)
        {
            throw new RegraNegocioException("A descrição deve ter no máximo 200 caracteres.");
        }

        // Regra central: o valor é sempre positivo; o tipo (receita/despesa)
        // é quem define o sinal. Isso impede saldo errado por sinal digitado.
        if (valor <= 0)
        {
            throw new RegraNegocioException("O valor da transação deve ser maior que zero.");
        }

        if (data > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new RegraNegocioException("A data da transação não pode ser futura.");
        }

        if (categoria.Tipo != tipo)
        {
            throw new RegraNegocioException(
                $"A categoria '{categoria.Nome}' é de {categoria.Tipo}, mas a transação é de {tipo}.");
        }
    }
}
