using System.Net;
using System.Text;
using System.Text.Json;
using MeiFinanceiro.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeiFinanceiro.Tests;

/// <summary>
/// Testes de integração da importação de CSV: sobe a API em memória
/// (banco em memória, sem Docker) e exercita preview + confirmação.
/// </summary>
public sealed class ImportacaoApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ImportacaoApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<MeiFinanceiroDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<MeiFinanceiroDbContext>(options =>
                    options.UseInMemoryDatabase("mei-financeiro-importacao-testes"));
            });
        }).CreateClient();
    }

    [Fact]
    public async Task Preview_ClassificaDuplicadaNovaEErro()
    {
        var vendasId = await CategoriaIdAsync("Vendas");

        // Transação já salva: o CSV vai trazer uma linha igual a ela.
        var criar = await _client.PostAsync("/api/transacoes",
            JsonContent("{\"descricao\":\"Venda de bolo\",\"valor\":150,\"tipo\":\"Receita\",\"data\":\"2026-11-05\",\"categoriaId\":" + vendasId + "}"));
        Assert.Equal(HttpStatusCode.Created, criar.StatusCode);

        var csv = "descricao;valor;tipo;data;categoria\n"
            + "Venda de bolo;150,00;Receita;05/11/2026;Vendas\n"
            + "Venda de torta;200,00;Receita;06/11/2026;Vendas\n"
            + "Sem valor;0;Receita;06/11/2026;Vendas";

        var resposta = await PostCsvAsync(csv);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        using var doc = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var raiz = doc.RootElement;
        Assert.Equal(3, raiz.GetProperty("totalLinhas").GetInt32());
        Assert.Equal(1, raiz.GetProperty("paraImportar").GetInt32());
        Assert.Equal(1, raiz.GetProperty("duplicadas").GetInt32());
        Assert.Equal(1, raiz.GetProperty("comErro").GetInt32());

        var linhas = raiz.GetProperty("linhas");
        Assert.Equal("Duplicada", linhas[0].GetProperty("status").GetString());
        Assert.Equal("Importar", linhas[1].GetProperty("status").GetString());
        Assert.Equal(vendasId, linhas[1].GetProperty("categoriaId").GetInt32());
        Assert.Equal("Erro", linhas[2].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Confirmar_ImportaEIgnoraDuplicadaNaSegundaVez()
    {
        var vendasId = await CategoriaIdAsync("Vendas");
        var corpo = "{\"linhas\":[{\"descricao\":\"Venda confirmada\",\"valor\":100,\"tipo\":\"Receita\",\"data\":\"2026-11-07\",\"categoriaId\":" + vendasId + "}]}";

        var primeira = await _client.PostAsync("/api/transacoes/importar/confirmar", JsonContent(corpo));
        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        using (var doc = JsonDocument.Parse(await primeira.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("importadas").GetInt32());
            Assert.Equal(0, doc.RootElement.GetProperty("duplicadas").GetInt32());
        }

        var segunda = await _client.PostAsync("/api/transacoes/importar/confirmar", JsonContent(corpo));
        using (var doc = JsonDocument.Parse(await segunda.Content.ReadAsStringAsync()))
        {
            Assert.Equal(0, doc.RootElement.GetProperty("importadas").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("duplicadas").GetInt32());
        }

        var lista = await _client.GetAsync("/api/transacoes");
        var texto = await lista.Content.ReadAsStringAsync();
        Assert.Contains("Venda confirmada", texto);
    }

    private async Task<int> CategoriaIdAsync(string nome)
    {
        var resposta = await _client.GetAsync("/api/categorias");
        resposta.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        foreach (var categoria in doc.RootElement.EnumerateArray())
        {
            if (categoria.GetProperty("nome").GetString() == nome)
            {
                return categoria.GetProperty("id").GetInt32();
            }
        }

        throw new InvalidOperationException($"Categoria '{nome}' não encontrada (seed não rodou?).");
    }

    private async Task<HttpResponseMessage> PostCsvAsync(string csv)
    {
        using var conteudo = new MultipartFormDataContent();
        conteudo.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "arquivo", "extrato.csv");
        return await _client.PostAsync("/api/transacoes/importar/preview", conteudo);
    }

    private static StringContent JsonContent(string json) =>
        new(json, Encoding.UTF8, "application/json");
}
