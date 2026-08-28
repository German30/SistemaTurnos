# syntax=docker/dockerfile:1

# ---------------------------------------------------------------------------
# Etapa de build: restaura, compila y publica la API
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore primero (capa cacheable mientras no cambien los .csproj)
COPY SistemaTurnos.sln ./
COPY src/SistemaTurnos.Api/SistemaTurnos.Api.csproj src/SistemaTurnos.Api/
RUN dotnet restore src/SistemaTurnos.Api/SistemaTurnos.Api.csproj

# Copia el resto del código y publica
COPY . .
RUN dotnet publish src/SistemaTurnos.Api/SistemaTurnos.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------------------------------------------------------------------------
# Etapa final: solo el runtime de ASP.NET + los artefactos publicados
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# curl para el HEALTHCHECK
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    HttpsRedirection=false

EXPOSE 8080

COPY --from=build /app/publish .

# La imagen de .NET trae el usuario no-root 'app'
USER $APP_UID

HEALTHCHECK --interval=15s --timeout=3s --start-period=40s --retries=5 \
    CMD curl -fsS http://localhost:8080/api/health || exit 1

ENTRYPOINT ["dotnet", "SistemaTurnos.Api.dll"]
