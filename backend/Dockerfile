# syntax=docker/dockerfile:1
# Contexto de build: a raiz do repositório (ver docker-compose.yml).

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MeiFinanceiro.sln ./
COPY backend/src/MeiFinanceiro.Api/MeiFinanceiro.Api.csproj src/MeiFinanceiro.Api/
COPY backend/src/MeiFinanceiro.Domain/MeiFinanceiro.Domain.csproj src/MeiFinanceiro.Domain/
COPY backend/src/MeiFinanceiro.Infrastructure/MeiFinanceiro.Infrastructure.csproj src/MeiFinanceiro.Infrastructure/
RUN dotnet restore "src/MeiFinanceiro.Api/MeiFinanceiro.Api.csproj"
COPY backend/ .
# Restaurar de novo após copiar o código: o restore anterior só viu os
# .csproj, e o publish --no-restore falha se algum pacote estiver ausente.
RUN dotnet restore "src/MeiFinanceiro.Api/MeiFinanceiro.Api.csproj"
RUN dotnet publish "src/MeiFinanceiro.Api/MeiFinanceiro.Api.csproj" -c Release -o /app/publish --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 5000
ENTRYPOINT ["dotnet", "MeiFinanceiro.Api.dll"]
