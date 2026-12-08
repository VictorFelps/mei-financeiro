using System.ComponentModel.DataAnnotations;
using MeiFinanceiro.Domain;

namespace MeiFinanceiro.Api.Dtos;

/// <summary>Dados para criar ou atualizar uma transação.</summary>
public sealed record TransacaoCreateDto(
    [Required, MaxLength(200)] string Descricao,
    [Required, Range(0.01, 999999999.99)] decimal Valor,
    [Required] TipoTransacao Tipo,
    [Required] DateOnly Data,
    [Required] int CategoriaId);

/// <summary>Transação como devolvida pela API.</summary>
public sealed record TransacaoDto(
    int Id,
    string Descricao,
    decimal Valor,
    TipoTransacao Tipo,
    DateOnly Data,
    int CategoriaId,
    string CategoriaNome,
    DateTime CriadoEm)
{
    public static TransacaoDto De(Transacao t) => new(
        t.Id,
        t.Descricao,
        t.Valor,
        t.Tipo,
        t.Data,
        t.CategoriaId,
        t.Categoria?.Nome ?? string.Empty,
        t.CriadoEm);
}

/// <summary>Dados para criar ou atualizar uma categoria.</summary>
public sealed record CategoriaCreateDto(
    [Required, MaxLength(100)] string Nome,
    [Required] TipoTransacao Tipo);

/// <summary>Categoria como devolvida pela API.</summary>
public sealed record CategoriaDto(int Id, string Nome, TipoTransacao Tipo)
{
    public static CategoriaDto De(Categoria c) => new(c.Id, c.Nome, c.Tipo);
}

/// <summary>Resumo do mês para o dashboard.</summary>
public sealed record DashboardResumoDto(
    decimal Saldo,
    decimal TotalReceitas,
    decimal TotalDespesas,
    IReadOnlyDictionary<string, decimal> DespesasPorCategoria,
    int QuantidadeTransacoes);

/// <summary>Uma linha do CSV na pré-visualização da importação.</summary>
public sealed record ImportacaoPreviewLinhaDto(
    int Numero,
    string Descricao,
    decimal Valor,
    TipoTransacao Tipo,
    DateOnly Data,
    string CategoriaNome,
    int? CategoriaId,
    StatusImportacao Status,
    string? Motivo);

/// <summary>Resultado da pré-visualização da importação de CSV.</summary>
public sealed record ImportacaoPreviewDto(
    int TotalLinhas,
    int ParaImportar,
    int Duplicadas,
    int ComErro,
    List<ImportacaoPreviewLinhaDto> Linhas);

/// <summary>Uma linha confirmada para importar (categoria já resolvida).</summary>
public sealed record ImportacaoLinhaConfirmarDto(
    [Required, MaxLength(200)] string Descricao,
    [Required, Range(0.01, 999999999.99)] decimal Valor,
    [Required] TipoTransacao Tipo,
    [Required] DateOnly Data,
    [Required] int CategoriaId);

/// <summary>Confirmação da importação: as linhas que o usuário aprovou no preview.</summary>
public sealed record ImportacaoConfirmarDto(List<ImportacaoLinhaConfirmarDto> Linhas);

/// <summary>Uma linha que não pôde ser importada na confirmação.</summary>
public sealed record ImportacaoErroDto(string Descricao, string Motivo);

/// <summary>Resultado da confirmação da importação de CSV.</summary>
public sealed record ImportacaoResultadoDto(
    int Importadas,
    int Duplicadas,
    List<ImportacaoErroDto> Erros);
