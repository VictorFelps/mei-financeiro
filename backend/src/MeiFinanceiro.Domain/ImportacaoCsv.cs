using System.Globalization;

namespace MeiFinanceiro.Domain;

/// <summary>
/// Uma linha de extrato lida do CSV (antes de virar uma <see cref="Transacao"/>).
/// </summary>
public sealed record LinhaExtrato(
    string Descricao,
    decimal Valor,
    TipoTransacao Tipo,
    DateOnly Data,
    string CategoriaNome);

/// <summary>Resultado da leitura de uma linha do CSV.</summary>
public sealed record LinhaCsvLida(int Numero, LinhaExtrato? Linha, string? Erro)
{
    public bool Valida => Linha is not null;
}

/// <summary>Status de uma linha na pré-visualização da importação.</summary>
public enum StatusImportacao
{
    Importar,
    Duplicada,
    Erro
}

/// <summary>Uma linha classificada na pré-visualização da importação.</summary>
public sealed record LinhaPreVisualizada(
    LinhaExtrato Linha,
    StatusImportacao Status,
    string? Motivo);

/// <summary>
/// Leitura e classificação de extratos em CSV. Não depende de banco:
/// a API resolve as categorias e consulta as transações existentes,
/// e esta classe só cuida de parse e detecção de duplicadas.
/// </summary>
public static class ImportacaoCsv
{
    /// <summary>
    /// Formato esperado (com cabeçalho, separador ; ou ,):
    /// descricao;valor;tipo;data;categoria
    /// - valor: 1234,56 ou 1234.56 (o sinal é dado pelo tipo)
    /// - tipo: Receita ou Despesa
    /// - data: DD/MM/AAAA ou AAAA-MM-DD
    /// - categoria: nome de uma categoria existente (vazio = padrão do tipo)
    /// </summary>
    public static List<LinhaCsvLida> Ler(string conteudo)
    {
        var resultado = new List<LinhaCsvLida>();

        if (string.IsNullOrWhiteSpace(conteudo))
        {
            throw new RegraNegocioException("O arquivo CSV está vazio.");
        }

        var linhas = conteudo
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        if (linhas.Count == 0)
        {
            throw new RegraNegocioException("O arquivo CSV está vazio.");
        }

        var indice = 0;
        if (EhCabecalho(linhas[0]))
        {
            ValidarCabecalho(linhas[0]);
            indice = 1;
        }

        for (var i = indice; i < linhas.Count; i++)
        {
            resultado.Add(LerLinha(i + 1, linhas[i]));
        }

        return resultado;
    }

    /// <summary>
    /// Classifica as linhas válidas: duplicada é a que já existe uma transação
    /// com mesma descrição (sem diferenciar maiúsculas), mesmo valor e mesma
    /// data — ou a segunda ocorrência da mesma linha dentro do próprio arquivo.
    /// </summary>
    public static List<LinhaPreVisualizada> Classificar(
        IEnumerable<LinhaExtrato> linhas,
        IEnumerable<Transacao> existentes)
    {
        var chavesExistentes = new HashSet<string>(
            existentes.Select(Chave),
            StringComparer.OrdinalIgnoreCase);
        var chavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var resultado = new List<LinhaPreVisualizada>();
        foreach (var linha in linhas)
        {
            var chave = Chave(linha);
            if (chavesExistentes.Contains(chave) || !chavesVistas.Add(chave))
            {
                resultado.Add(new LinhaPreVisualizada(
                    linha,
                    StatusImportacao.Duplicada,
                    "Já existe uma transação com a mesma descrição, valor e data."));
            }
            else
            {
                resultado.Add(new LinhaPreVisualizada(linha, StatusImportacao.Importar, null));
            }
        }

        return resultado;
    }

    /// <summary>
    /// Chave de duplicidade: descrição normalizada + valor + data.
    /// O valor é formatado com 2 casas decimais e cultura invariante:
    /// sem isso, 150m (vindo do JSON, escala 0) vira "150" e 150,00m
    /// (vindo do CSV, escala 2) vira "150,00" — e a mesma transação
    /// não seria reconhecida como duplicada.
    /// </summary>
    public static string Chave(LinhaExtrato linha) =>
        $"{linha.Descricao.Trim().ToLowerInvariant()}|{linha.Valor.ToString("F2", CultureInfo.InvariantCulture)}|{linha.Data:yyyy-MM-dd}";

    /// <summary>Chave de duplicidade de uma transação já salva.</summary>
    public static string Chave(Transacao transacao) =>
        $"{transacao.Descricao.Trim().ToLowerInvariant()}|{transacao.Valor.ToString("F2", CultureInfo.InvariantCulture)}|{transacao.Data:yyyy-MM-dd}";

    private static bool EhCabecalho(string linha) =>
        linha.ToLowerInvariant().Contains("descricao");

    private static void ValidarCabecalho(string cabecalho)
    {
        var colunas = Dividir(cabecalho).Select(c => c.Trim().ToLowerInvariant()).ToList();
        var esperadas = new[] { "descricao", "valor", "tipo", "data", "categoria" };
        if (!esperadas.SequenceEqual(colunas))
        {
            throw new RegraNegocioException(
                "O CSV precisa do cabeçalho: descricao;valor;tipo;data;categoria");
        }
    }

    private static LinhaCsvLida LerLinha(int numero, string linha)
    {
        var campos = Dividir(linha);
        if (campos.Count != 5)
        {
            return new LinhaCsvLida(numero, null,
                $"Esperava 5 colunas (descricao;valor;tipo;data;categoria), encontrei {campos.Count}.");
        }

        var descricao = campos[0].Trim();
        if (descricao.Length == 0)
        {
            return new LinhaCsvLida(numero, null, "A descrição é obrigatória.");
        }

        if (descricao.Length > 200)
        {
            return new LinhaCsvLida(numero, null, "A descrição deve ter no máximo 200 caracteres.");
        }

        if (!TentarLerValor(campos[1], out var valor) || valor <= 0)
        {
            return new LinhaCsvLida(numero, null,
                $"Valor inválido: '{campos[1]}'. Use um número maior que zero, ex.: 850,00.");
        }

        if (!TentarLerTipo(campos[2], out var tipo))
        {
            return new LinhaCsvLida(numero, null,
                $"Tipo inválido: '{campos[2]}'. Use Receita ou Despesa.");
        }

        if (!TentarLerData(campos[3], out var data))
        {
            return new LinhaCsvLida(numero, null,
                $"Data inválida: '{campos[3]}'. Use DD/MM/AAAA ou AAAA-MM-DD.");
        }

        return new LinhaCsvLida(numero,
            new LinhaExtrato(descricao, valor, tipo, data, campos[4].Trim()), null);
    }

    /// <summary>Divide uma linha por ; ou , respeitando campos entre aspas.</summary>
    private static List<string> Dividir(string linha)
    {
        var separador = linha.Contains(';') ? ';' : ',';
        var campos = new List<string>();
        var atual = new System.Text.StringBuilder();
        var entreAspas = false;

        for (var i = 0; i < linha.Length; i++)
        {
            var c = linha[i];
            if (c == '"')
            {
                if (entreAspas && i + 1 < linha.Length && linha[i + 1] == '"')
                {
                    atual.Append('"');
                    i++;
                }
                else
                {
                    entreAspas = !entreAspas;
                }
            }
            else if (c == separador && !entreAspas)
            {
                campos.Add(atual.ToString());
                atual.Clear();
            }
            else
            {
                atual.Append(c);
            }
        }

        campos.Add(atual.ToString());
        return campos;
    }

    private static bool TentarLerValor(string texto, out decimal valor)
    {
        valor = 0;
        var normalizado = texto.Trim().Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();

        // pt-BR: 1.234,56 -> 1234.56 ; já sem vírgula, 1234.56 vale como está.
        if (normalizado.Contains(','))
        {
            normalizado = normalizado.Replace(".", string.Empty).Replace(',', '.');
        }

        return decimal.TryParse(normalizado, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
    }

    private static bool TentarLerTipo(string texto, out TipoTransacao tipo)
    {
        var normalizado = texto.Trim().ToLowerInvariant();
        switch (normalizado)
        {
            case "receita":
            case "entrada":
            case "r":
                tipo = TipoTransacao.Receita;
                return true;
            case "despesa":
            case "saida":
            case "saída":
            case "d":
                tipo = TipoTransacao.Despesa;
                return true;
            default:
                tipo = default;
                return false;
        }
    }

    private static bool TentarLerData(string texto, out DateOnly data)
    {
        var formatos = new[] { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
        return DateOnly.TryParseExact(
            texto.Trim(), formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
    }
}
