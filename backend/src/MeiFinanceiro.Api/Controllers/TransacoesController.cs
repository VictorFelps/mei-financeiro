using MeiFinanceiro.Api.Dtos;
using MeiFinanceiro.Domain;
using MeiFinanceiro.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MeiFinanceiro.Api.Controllers;

/// <summary>CRUD de transações (receitas e despesas).</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class TransacoesController : ControllerBase
{
    private readonly ITransacaoRepository _transacoes;
    private readonly ICategoriaRepository _categorias;

    public TransacoesController(ITransacaoRepository transacoes, ICategoriaRepository categorias)
    {
        _transacoes = transacoes;
        _categorias = categorias;
    }

    /// <summary>Lista transações, com filtros opcionais de período, categoria e tipo.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TransacaoDto>>> Listar(
        [FromQuery] DateOnly? inicio,
        [FromQuery] DateOnly? fim,
        [FromQuery] int? categoriaId,
        [FromQuery] TipoTransacao? tipo,
        CancellationToken ct)
    {
        var lista = await _transacoes.ListarAsync(inicio, fim, categoriaId, ct, tipo);
        return Ok(lista.Select(TransacaoDto.De));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransacaoDto>> Buscar(int id, CancellationToken ct)
    {
        var transacao = await _transacoes.BuscarPorIdAsync(id, ct);
        return transacao is null ? NotFound() : Ok(TransacaoDto.De(transacao));
    }

    [HttpPost]
    public async Task<ActionResult<TransacaoDto>> Criar([FromBody] TransacaoCreateDto dto, CancellationToken ct)
    {
        try
        {
            var categoria = await _categorias.BuscarPorIdAsync(dto.CategoriaId, ct);
            if (categoria is null)
            {
                return BadRequest("Categoria não encontrada.");
            }

            var transacao = new Transacao(dto.Descricao, dto.Valor, dto.Tipo, dto.Data, categoria);
            await _transacoes.AdicionarAsync(transacao, ct);

            return CreatedAtAction(nameof(Buscar), new { id = transacao.Id }, TransacaoDto.De(transacao));
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TransacaoDto>> Atualizar(
        int id, [FromBody] TransacaoCreateDto dto, CancellationToken ct)
    {
        try
        {
            var transacao = await _transacoes.BuscarPorIdAsync(id, ct);
            if (transacao is null)
            {
                return NotFound();
            }

            var categoria = await _categorias.BuscarPorIdAsync(dto.CategoriaId, ct);
            if (categoria is null)
            {
                return BadRequest("Categoria não encontrada.");
            }

            transacao.Atualizar(dto.Descricao, dto.Valor, dto.Data, categoria);
            // A entidade já está sendo rastreada pelo EF Core; basta salvar.
            await _transacoes.SalvarAsync(ct);

            return Ok(TransacaoDto.De(transacao));
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct)
    {
        var transacao = await _transacoes.BuscarPorIdAsync(id, ct);
        if (transacao is null)
        {
            return NotFound();
        }

        await _transacoes.RemoverAsync(transacao, ct);
        return NoContent();
    }
}
