# Decisões de arquitetura

Registro curto das decisões que moldaram o projeto (formato ADR simplificado).

## ADR 1 — PostgreSQL como banco de dados

- **Data:** 2026-12-08
- **Contexto:** o sistema precisa guardar transações e categorias com integridade (valores em dinheiro, datas, relacionamentos) e rodar igual em desenvolvimento, Docker e CI.
- **Decisão:** PostgreSQL 16.
- **Por quê:**
  - Tipo `decimal(18,2)` nativo para dinheiro, sem erro de arredondamento de ponto flutuante.
  - Suporte a `DateOnly` via Npgsql, que é o tipo usado no domínio para a data da transação.
  - É o banco que o autor já usa (está no README do perfil) e é o padrão de mercado para APIs .NET.
- **Alternativas consideradas:** SQLite (simples demais — não testa o ambiente real de produção) e MySQL (menos afinidade com o ecossistema .NET/EF Core).
- **Consequência:** o projeto exige um Postgres rodando (o `docker-compose.yml` já sobe um).

## ADR 2 — Entity Framework Core como ORM

- **Data:** 2026-12-08
- **Contexto:** persistir as entidades de domínio (Transacao, Categoria) com o mínimo de código repetido e com migrations no futuro.
- **Decisão:** EF Core 8 + provedor Npgsql.
- **Por quê:**
  - Mapeamento por convenção + `IEntityTypeConfiguration` implícita no `OnModelCreating` mantém o código enxuto.
  - Change tracking resolve o update de entidades já carregadas sem SQL manual.
  - Permite trocar o banco nos testes por InMemory (é o que o teste de fumaça da API faz).
- **Alternativas consideradas:** Dapper (mais SQL manual, mais rápido, mas mais código para um projeto de portfólio) e ADO.NET puro (descartado — verboso demais).
- **Consequência:** o domínio precisa de um construtor sem parâmetros (exigido pelo EF Core) — ele é privado, então as regras de criação continuam passando pelo construtor público validado.

## ADR 3 — Arquitetura em camadas (Api / Domain / Infrastructure)

- **Data:** 2026-12-08
- **Contexto:** separar regras de negócio de detalhes de infra (banco, HTTP) para o projeto ser testável e fácil de explicar em entrevista.
- **Decisão:** três projetos — `Domain` (sem dependências), `Infrastructure` (EF Core, repositórios) e `Api` (controllers, DTOs, DI).
- **Por quê:**
  - As regras (valor positivo, categoria do mesmo tipo, saldo por período) vivem no domínio e são testadas sem banco.
  - A API só conhece DTOs e repositórios; trocar o Postgres no futuro não toca o domínio.
- **Consequência:** um pouco mais de cerimônia que um projeto de camada única, mas é exatamente o ponto que o projeto quer demonstrar (arquitetura + testes).

## ADR 4 — React + TypeScript com Vite no front-end

- **Data:** 2026-12-08
- **Contexto:** o autor já trabalha com React (projeto 100Fila) e o front precisa consumir a API com tipos seguros.
- **Decisão:** Vite + React 18 + TypeScript + React Router + Recharts, com cliente HTTP tipado em `src/services/api.ts`.
- **Por quê:**
  - Os tipos do front espelham os DTOs da API — divergência vira erro de compilação, não bug em produção.
  - Vite tem build rápido e o proxy de desenvolvimento resolve o CORS sem configuração extra na API.
- **Consequência:** o deploy do front é um build estático servido por nginx (ver `frontend/Dockerfile`).
## ADR 5 — Importação de CSV em dois passos (preview + confirmação)

- **Data:** 2026-12-08
- **Contexto:** o MEI recebe o extrato do banco em CSV e quer lançar muitas transações de uma vez, sem digitar uma a uma — mas sem importar a mesma transação duas vezes.
- **Decisão:** dois endpoints — `POST /api/transacoes/importar/preview` (analisa e classifica, não salva nada) e `POST /api/transacoes/importar/confirmar` (salva só as linhas aprovadas).
- **Por quê:**
  - A pré-visualização deixa o usuário ver duplicadas e erros antes de qualquer escrita no banco.
  - O parse e a detecção de duplicadas vivem no domínio (`ImportacaoCsv`, sem dependência de banco) e são cobertos por testes unitários; a API só resolve categorias e persiste.
  - Duplicada = mesma descrição (sem diferenciar maiúsculas) + mesmo valor + mesma data. É a definição mais simples que cobre o caso real (o mesmo extrato importado duas vezes).
- **Alternativas consideradas:** importar direto sem preview (mais simples, mas arriscado — um CSV errado sujaria o banco) e detectar duplicadas só por valor+data (falso positivo quando duas compras iguais caem no mesmo dia).
- **Consequência:** o front precisa de duas chamadas (preview e confirmar) em vez de uma; em troca, a importação é reversível na prática — nada entra sem o usuário ver antes.

## ADR 6 — Enums como texto no JSON

- **Data:** 2026-12-08
- **Contexto:** o front compara o tipo da transação com texto (`'Receita'` / `'Despesa'`), mas o `System.Text.Json` serializa enums como número por padrão — o campo de categoria ficava vazio no formulário.
- **Decisão:** `JsonStringEnumConverter` global na API (`AddJsonOptions` no `Program.cs`).
- **Por quê:** o JSON fica legível (`"tipo": "Despesa"` em vez de `2`) e o front e a API falam a mesma língua, sem conversão manual.
- **Consequência:** qualquer enum novo na API já sai como texto automaticamente.

