using System.Text.Json.Serialization;
using MeiFinanceiro.Domain;
using MeiFinanceiro.Infrastructure;
using MeiFinanceiro.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Controllers + Swagger (documentação em /swagger, em desenvolvimento).
// JsonStringEnumConverter: o enum TipoTransacao vai como "Receita"/"Despesa"
// no JSON, e não como 1/2. Sem ele o front (que compara com string)
// não encontra nenhuma categoria do tipo e o campo fica vazio — e o POST
// com tipo em texto também seria rejeitado com 400.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "MEI Financeiro API", Version = "v1" });
});

// Postgres via EF Core. A connection string vem de appsettings.json
// ou da variável de ambiente ConnectionStrings__DefaultConnection
// (é assim que o docker-compose injeta a do container do Postgres).
builder.Services.AddDbContext<MeiFinanceiroDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositórios.
builder.Services.AddScoped<ITransacaoRepository, TransacaoRepository>();
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();

// CORS liberado para o front-end local / do docker-compose.
// TODO (v0.3): restringir às origens do front em produção.
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// Health check simples, sem depender do banco (usado pelo teste de fumaça
// e pelo healthcheck do docker-compose).
app.MapGet("/health", () => Results.Ok(new { status = "ok", servico = "mei-financeiro-api" }));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();

// Cria o banco/tabelas e semeia categorias padrão na primeira execução.
// Em produção, prefira migrations (dotnet ef migrations add ...).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MeiFinanceiroDbContext>();
    await db.Database.EnsureCreatedAsync();

    if (!await db.Categorias.AnyAsync())
    {
        db.Categorias.AddRange(
            new Categoria("Vendas", TipoTransacao.Receita),
            new Categoria("Serviços prestados", TipoTransacao.Receita),
            new Categoria("Outras receitas", TipoTransacao.Receita),
            new Categoria("Aluguel", TipoTransacao.Despesa),
            new Categoria("Marketing", TipoTransacao.Despesa),
            new Categoria("Impostos", TipoTransacao.Despesa),
            new Categoria("Outras despesas", TipoTransacao.Despesa));
        await db.SaveChangesAsync();
    }
}

await app.RunAsync();

// Necessário para WebApplicationFactory nos testes de API.
public partial class Program
{
}
