using MeiFinanceiro.Api.Dtos;
using MeiFinanceiro.Domain;
using MeiFinanceiro.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MeiFinanceiro.Api.Controllers;

/// <summary>
/// Importação de extrato em CSV, em dois passos: pré-visualização
/// (POST .../preview) e confirmação (POST .../confirmar).
/// A pré-visualização não salva nada: ela mostra o que seria importado,
/// o que é duplicado e o que tem erro, para o usuário confirmar.
/// </summary>
[ApiController]
[Route("api/transacoes/importar")]
public sealed class ImportacaoController : ControllerBase
{
    private readonly ITransacaoRepository _transacoes;
    private readonly ICategoriaRepository _categorias;

    public ImportacaoController(ITransacaoRepository transacoes, ICategoriaRepository categorias)
    {
        _transacoes = transacoes;
        _categorias = categorias;
    }

    /// <summary>
    /// Analisa um arquivo CSV e devolve a pré-visualização das linhas.
    /// Formato: descricao;valor;tipo;data;categoria (ver README).
    /// </summary>
    [HttpPost("preview")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<ImportacaoPreviewDto>> Preview(
        [FromForm] IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo is null || arquivo.Length == 0)
        {
            return BadRequest("Envie um arquivo CSV.");
        }

        if (!arquivo.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("O arquivo precisa ter extensão .csv.");
        }

        string conteudo;
        using (var leitor = new StreamReader(arquivo.OpenReadStream(), detectEncodingFromByteOrderMarks: true))
        {
            conteudo = await leitor.ReadToEndAsync(ct);
        }

        List<LinhaCsvLida> linhasLidas;
        try
        {
            linhasLidas = ImportacaoCsv.Ler(conteudo);
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ex.Message);
        }

        var categorias = await _categorias.ListarAsync(tipo: null, ct);
        var existentes = await _transacoes.ListarAsync(null, null, null, ct);

        var linhasValidas = linhasLidas.Where(l => l.Valida).Select(l => l.Linha!).ToList();
        var numerosValidos = linhasLidas.Where(l => l.Valida).Select(l => l.Numero).ToList();
        var classificadas = ImportacaoCsv.Classificar(linhasValidas, existentes);

        var linhasDto = new List<ImportacaoPreviewLinhaDto>();
        foreach (var lida in linhasLidas.Where(l => !l.Valida))
        {
            linhasDto.Add(new ImportacaoPreviewLinhaDto(
                lida.Numero, string.Empty, 0, TipoTransacao.Despesa, default,
                string.Empty, null, StatusImportacao.Erro, lida.Erro));
        }

        // classificadas está na mesma ordem das linhas válidas.
        for (var i = 0; i < classificadas.Count; i++)
        {
            var item = classificadas[i];
            var (categoria, motivo) = ResolverCategoria(item.Linha, categorias);
            var status = item.Status;
            if (categoria is null && status == StatusImportacao.Importar)
            {
                status = StatusImportacao.Erro;
            }

            linhasDto.Add(new ImportacaoPreviewLinhaDto(
                numerosValidos[i],
                item.Linha.Descricao,
                item.Linha.Valor,
                item.Linha.Tipo,
                item.Linha.Data,
                categoria?.Nome ?? item.Linha.CategoriaNome,
                categoria?.Id,
                status,
                motivo ?? item.Motivo));
        }

        linhasDto = linhasDto.OrderBy(l => l.Numero).ToList();

        return Ok(new ImportacaoPreviewDto(
            TotalLinhas: linhasDto.Count,
            ParaImportar: linhasDto.Count(l => l.Status == StatusImportacao.Importar),
            Duplicadas: linhasDto.Count(l => l.Status == StatusImportacao.Duplicada),
            ComErro: linhasDto.Count(l => l.Status == StatusImportacao.Erro),
            Linhas: linhasDto));
    }

    /// <summary>
    /// Importa as linhas confirmadas pelo usuário. Duplicadas (mesma descrição,
    /// valor e data de uma transação já salva) são ignoradas e contadas, e
    /// linhas inválidas são devolvidas em <see cref="ImportacaoResultadoDto.Erros"/>.
    /// </summary>
    [HttpPost("confirmar")]
    public async Task<ActionResult<ImportacaoResultadoDto>> Confirmar(
        [FromBody] ImportacaoConfirmarDto dto, CancellationToken ct)
    {
        if (dto.Linhas is null || dto.Linhas.Count == 0)
        {
            return BadRequest("Nenhuma linha para importar.");
        }

        var existentes = await _transacoes.ListarAsync(null, null, null, ct);
        var chavesExistentes = new HashSet<string>(
            existentes.Select(ImportacaoCsv.Chave), StringComparer.OrdinalIgnoreCase);

        var importadas = 0;
        var duplicadas = 0;
        var erros = new List<ImportacaoErroDto>();

        foreach (var linha in dto.Linhas)
        {
            var categoria = await _categorias.BuscarPorIdAsync(linha.CategoriaId, ct);
            if (categoria is null)
            {
                erros.Add(new ImportacaoErroDto(linha.Descricao, "Categoria não encontrada."));
                continue;
            }

            var extrato = new LinhaExtrato(
                linha.Descricao, linha.Valor, linha.Tipo, linha.Data, categoria.Nome);
            if (!chavesExistentes.Add(ImportacaoCsv.Chave(extrato)))
            {
                duplicadas++;
                continue;
            }

            try
            {
                var transacao = new Transacao(
                    linha.Descricao, linha.Valor, linha.Tipo, linha.Data, categoria);
                await _transacoes.AdicionarAsync(transacao, ct);
                importadas++;
            }
            catch (RegraNegocioException ex)
            {
                erros.Add(new ImportacaoErroDto(linha.Descricao, ex.Message));
            }
        }

        return Ok(new ImportacaoResultadoDto(importadas, duplicadas, erros));
    }

    /// <summary>
    /// Resolve a categoria de uma linha: pelo nome (mesmo tipo) ou, se o
    /// nome vier vazio, pela categoria padrão do tipo. Devolve null quando
    /// o nome informado não existe.
    /// </summary>
    private static (Categoria? Categoria, string? Motivo) ResolverCategoria(
        LinhaExtrato linha, List<Categoria> categorias)
    {
        if (string.IsNullOrWhiteSpace(linha.CategoriaNome))
        {
            var padrao = linha.Tipo == TipoTransacao.Receita ? "Outras receitas" : "Outras despesas";
            var encontrada = categorias.FirstOrDefault(c =>
                c.Tipo == linha.Tipo &&
                string.Equals(c.Nome, padrao, StringComparison.OrdinalIgnoreCase));
            return encontrada is null
                ? (null, $"Categoria padrão '{padrao}' não encontrada. Crie-a na página Categorias.")
                : (encontrada, null);
        }

        var categoria = categorias.FirstOrDefault(c =>
            c.Tipo == linha.Tipo &&
            string.Equals(c.Nome, linha.CategoriaNome, StringComparison.OrdinalIgnoreCase));

        return categoria is null
            ? (null, $"Categoria '{linha.CategoriaNome}' não encontrada para o tipo {linha.Tipo}. Crie-a na página Categorias ou deixe em branco para usar a padrão.")
            : (categoria, null);
    }
}
