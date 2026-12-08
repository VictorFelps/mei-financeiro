# MEI Financeiro

Sistema financeiro simples para microempreendedor individual: registre receitas e despesas, organize por categoria e veja para onde o dinheiro está indo no dashboard.

**Stack:** .NET 8 · ASP.NET Core · Entity Framework Core · PostgreSQL · React + TypeScript · Docker

## O que ele faz

- Cadastro de transações (receita/despesa) com categoria e data, incluindo **edição** e filtros por período, tipo e categoria
- Cadastro de categorias, separadas por tipo (receita ou despesa)
- Dashboard com saldo, entradas/saídas do mês e gráfico de despesas por categoria, com **navegação entre meses**
- **Importação de extrato em CSV** com pré-visualização e detecção de duplicadas
- Relatórios por período (por categoria e por data)
- Regras de domínio validadas e testadas: valor sempre positivo (o tipo define o sinal), transação e categoria do mesmo tipo, sem data futura
- Testes automatizados (xUnit) das regras de domínio, da importação de CSV e teste de fumaça da API

## Como rodar

Pré-requisitos: [Docker](https://docs.docker.com/get-docker/) e Docker Compose.

```bash
docker compose up --build
```

- Front-end: http://localhost:3000
- API: http://localhost:5000 (documentação Swagger em http://localhost:5000/swagger)
- Postgres: localhost:5432 (banco `mei_financeiro`, usuário/senha `postgres` — só para desenvolvimento)

Na primeira execução a API cria as tabelas e semeia 7 categorias padrão (Vendas, Serviços prestados, Outras receitas, Aluguel, Marketing, Impostos e Outras despesas).

### Rodar sem Docker

Backend (precisa do [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) e de um Postgres rodando):

```bash
dotnet run --project backend/src/MeiFinanceiro.Api
```

Front-end (precisa do [Node 20+](https://nodejs.org/)):

```bash
cd frontend
npm install
npm run dev
```

### Testes

```bash
dotnet test MeiFinanceiro.sln
```

## Importar extrato em CSV

Na página **Transações**, na seção "Importar extrato (CSV)", escolha um arquivo `.csv` e clique em **Analisar arquivo**. Você vê a pré-visualização antes de confirmar: o que vai ser importado, o que já existe (duplicado) e o que tem erro. Só depois clique em **Confirmar importação**.

Formato (separador `;` ou `,`, com cabeçalho):

```csv
descricao;valor;tipo;data;categoria
Venda de bolo;150,00;Receita;05/11/2026;Vendas
Aluguel da loja;800,00;Despesa;01/11/2026;Aluguel
```

- `valor`: número maior que zero, com vírgula ou ponto (`150,00` ou `150.00`); o sinal é dado pelo tipo.
- `tipo`: `Receita` ou `Despesa`.
- `data`: `DD/MM/AAAA` ou `AAAA-MM-DD`.
- `categoria`: nome de uma categoria já cadastrada, do mesmo tipo. Se ficar em branco, usa a categoria padrão do tipo ("Outras receitas" ou "Outras despesas").
- **Duplicada** é a linha com mesma descrição, mesmo valor e mesma data de uma transação já salva (ou repetida dentro do próprio arquivo): ela é ignorada e contada, não importada duas vezes.

Um arquivo de exemplo está em [`docs/exemplo-extrato.csv`](docs/exemplo-extrato.csv), e dá para baixar um modelo direto na tela de importação.

## Estrutura

```
mei-financeiro/
├── backend/
│   ├── src/
│   │   ├── MeiFinanceiro.Api/            # ASP.NET Core 8 (controllers, DTOs, Swagger)
│   │   ├── MeiFinanceiro.Domain/         # Transacao, Categoria, regras, cálculo de saldo e importação de CSV
│   │   └── MeiFinanceiro.Infrastructure/ # EF Core + PostgreSQL, repositórios
│   └── tests/MeiFinanceiro.Tests/        # xUnit: regras de domínio, importação de CSV + fumaça da API
├── frontend/                             # React + TypeScript + Vite
│   ├── src/pages/                        # Dashboard, Transações, Categorias, Relatórios
│   ├── src/components/                   # Formulário, tabela, gráfico por categoria, importação de CSV
│   └── src/services/api.ts               # Cliente HTTP tipado
├── docs/decisoes.md                      # Decisões de arquitetura (ADRs)
├── docs/exemplo-extrato.csv              # Extrato de exemplo para testar a importação
└── docker-compose.yml                    # api + frontend + postgres
```

## Endpoints principais

| Método | Rota | Descrição |
| ------ | ---- | --------- |
| GET | `/health` | Health check da API |
| GET | `/api/transacoes?inicio=&fim=&categoriaId=&tipo=` | Lista transações (com filtros de período, categoria e tipo) |
| POST | `/api/transacoes` | Cria transação |
| PUT | `/api/transacoes/{id}` | Atualiza transação |
| DELETE | `/api/transacoes/{id}` | Exclui transação |
| POST | `/api/transacoes/importar/preview` | Analisa um CSV e devolve a pré-visualização (multipart, campo `arquivo`) |
| POST | `/api/transacoes/importar/confirmar` | Importa as linhas confirmadas no preview |
| GET/POST/PUT/DELETE | `/api/categorias` | CRUD de categorias |
| GET | `/api/dashboard/resumo?inicio=&fim=` | Saldo, totais e despesas por categoria |

## Roadmap

- [x] **v0.1** — CRUD de transações + categorias + dashboard + testes
- [x] **v0.2** — Importação de extrato em CSV (com pré-visualização e detecção de duplicadas) + relatório mensal por categoria + edição de transações e filtros
- [ ] **v0.3** — Autenticação (JWT), multi-usuário e deploy
