namespace MeiFinanceiro.Domain;

/// <summary>
/// Erro de regra de negócio do domínio. A API traduz esta exceção
/// em uma resposta 400 (Bad Request) com a mensagem da regra violada.
/// </summary>
public sealed class RegraNegocioException : Exception
{
    public RegraNegocioException(string mensagem) : base(mensagem)
    {
    }
}
