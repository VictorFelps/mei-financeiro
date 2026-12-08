using System.Net;
using MeiFinanceiro.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeiFinanceiro.Tests;

/// <summary>
/// Teste de fumaça da API: sobe a aplicação em memória e verifica que
/// o endpoint de health responde. O DbContext real (Postgres) é trocado
/// por um banco em memória, então o teste não precisa do Docker.
/// </summary>
public sealed class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("mei-financeiro-testes"));
            });
        }).CreateClient();
    }

    [Fact]
    public async Task Health_RetornaOk()
    {
        var resposta = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
