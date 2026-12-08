using MeiFinanceiro.Api.Dtos;
using MeiFinanceiro.Domain;
using MeiFinanceiro.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MeiFinanceiro.Api.Controllers;

/// <summary>CRUD de categorias.</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CategoriasController : ControllerBase
{
    private readonly ICategoriaRepository _categorias;

    public CategoriasController(ICategoriaRepository categorias) => _categorias = categorias;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoriaDto>>> Listar(
        [FromQuery] TipoTransacao? tipo, CancellationToken ct)
    {
        var lista = await _categorias.ListarAsync(tipo, ct);
        return Ok(lista.Select(CategoriaDto.De));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoriaDto>> Buscar(int id, CancellationToken ct)
    {
        var categoria = await _categorias.BuscarPorIdAsync(id, ct);
        return categoria is null ? NotFound() : Ok(CategoriaDto.De(categoria));
    }

    [HttpPost]
    public async Task<ActionResult<CategoriaDto>> Criar([FromBody] CategoriaCreateDto dto, CancellationToken ct)
    {
        try
        {
            var categoria = new Categoria(dto.Nome, dto.Tipo);
            await _categorias.AdicionarAsync(categoria, ct);
            return CreatedAtAction(nameof(Buscar), new { id = categoria.Id }, CategoriaDto.De(categoria));
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoriaDto>> Atualizar(
        int id, [FromBody] CategoriaCreateDto dto, CancellationToken ct)
    {
        var categoria = await _categorias.BuscarPorIdAsync(id, ct);
        if (categoria is null)
        {
            return NotFound();
        }

        try
        {
            categoria.Renomear(dto.Nome);
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ex.Message);
        }

        if (categoria.Tipo != dto.Tipo)
        {
            // Trocar o tipo de uma categoria com transações quebraria a regra
            // de que transação e categoria têm o mesmo tipo.
            if (await _categorias.ExisteTransacaoUsandoAsync(id, ct))
            {
                return BadRequest("Não é possível mudar o tipo de uma categoria que já tem transações.");
            }

            // Sem transações, permite recriar a categoria com o novo tipo.
            var nova = new Categoria(dto.Nome, dto.Tipo);
            await _categorias.RemoverAsync(categoria, ct);
            await _categorias.AdicionarAsync(nova, ct);
            return Ok(CategoriaDto.De(nova));
        }

        // O EF Core rastreia a entidade carregada; basta salvar a renomeação.
        await _categorias.SalvarAsync(ct);
        return Ok(CategoriaDto.De(categoria));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct)
    {
        var categoria = await _categorias.BuscarPorIdAsync(id, ct);
        if (categoria is null)
        {
            return NotFound();
        }

        if (await _categorias.ExisteTransacaoUsandoAsync(id, ct))
        {
            return BadRequest("Não é possível excluir uma categoria que já tem transações.");
        }

        await _categorias.RemoverAsync(categoria, ct);
        return NoContent();
    }
}
