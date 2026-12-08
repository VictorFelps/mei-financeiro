using MeiFinanceiro.Api.Dtos;
using MeiFinanceiro.Domain;
using MeiFinanceiro.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MeiFinanceiro.Api.Controllers;

/// <summary>Dados agregados para o dashboard do front-end.</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class DashboardController : ControllerBase
{
    private readonly ITransacaoRepository _transacoes;

    public DashboardController(ITransacaoRepository transacoes) => _transacoes = transacoes;

    /// <summary>
    /// Resumo do período (por padrão, o mês atual): saldo, totais e
    /// despesas por categoria. Query params: ?inicio=2026-12-01&amp;fim=2026-12-31
    /// </summary>
    [HttpGet("resumo")]
    public async Task<ActionResult<DashboardResumoDto>> Resumo(
        [FromQuery] DateOnly? inicio,
        [FromQuery] DateOnly? fim,
        CancellationToken ct)
    {
        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var dataInicio = inicio ?? new DateOnly(hoje.Year, hoje.Month, 1);
        var dataFim = fim ?? hoje;

        if (dataFim < dataInicio)
        {
            return BadRequest("A data final não pode ser anterior à data inicial.");
        }

        var lista = await _transacoes.ListarAsync(dataInicio, dataFim, categoriaId: null, ct);

        return Ok(new DashboardResumoDto(
            Saldo: CalculadoraSaldo.SaldoNoPeriodo(lista, dataInicio, dataFim),
            TotalReceitas: CalculadoraSaldo.TotalReceitas(lista, dataInicio, dataFim),
            TotalDespesas: CalculadoraSaldo.TotalDespesas(lista, dataInicio, dataFim),
            DespesasPorCategoria: CalculadoraSaldo.DespesasPorCategoria(lista, dataInicio, dataFim),
            QuantidadeTransacoes: lista.Count));
    }
}
